using JetBrains.Annotations;
using Study.Utilities;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.EventSystems;

namespace HareAndTortoise
{
    // 1. 스크롤을 올리면 확대, 내리면 축소   (position.y)
    // 2. 우클릭으로 카메라 위치 이동 (position.x, position.z)
    // -> 준비시간 동안엔 거북이 우클릭을 막아야만 정상적으로 먹힐 거임.
    // 3. 여유가 되면 카메라 이동에 제한을 걸어 맵 밖으로 볼 수 없게 할 것.
    
    public class PrepCameraController : MonoBehaviour
    {
        [Header("MoveSettings")]
        [SerializeField] private float zoomSpeed = 1.0f;
        [SerializeField] private float moveSpeed = 0.1f;
        [SerializeField] private float minSize = 10f;
        [SerializeField] private float maxSize = 60f;

        [Header("MapSettings")]
        [SerializeField] private Terrain terrain;
        [SerializeField] private GameObject landminePrefab;
        [SerializeField] private GameObject landminePreviewPrefab;
        [SerializeField] private float landmineHoverRadius = 0.3f;
        [SerializeField] private float removeClickMaxMove = 5f;
        private Vector2 mapMin;
        private Vector2 mapMax;

        private CinemachineCamera prepCamera;
        private GameObject landminePreview;
        private LandmineItem hoveredLandmine;
        // 우클릭을 누른 순간의 마우스 화면 위치. 뗄 때 비교해서 클릭인지 드래그인지 가림
        private Vector2 rightClickStartPosition;
        
        // 지뢰를 놓거나 철거할 수 있는 상태: 일시정지 아님 + 준비 단계 + 마우스가 UI 위가 아님
        private bool CanEditLandmines =>
            PauseController.IsPaused == false &&
            RaceManager.Instance.IsPreParing &&
            (EventSystem.current == null || EventSystem.current.IsPointerOverGameObject() == false);

        private void Awake()
        {
            prepCamera = GetComponent<CinemachineCamera>();

            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;

            mapMin = new Vector2(origin.x, origin.z);
            mapMax = new Vector2(origin.x + size.x, origin.z + size.z);

            landminePreview = Instantiate(landminePreviewPrefab);
            landminePreview.SetActive(false);
        }
        
        private void Update()
        {
            UpdateHoveredLandmine();
            UpdateLandminePreview();
            if (PauseController.IsPaused) return;
            if (RaceManager.Instance.IsPreParing == false) return;
            UpdateZoom();
            UpdateCameraMovement();
            MapPosition();
            PlaceLandmine();
            RemoveLandmine();
        }
        
        public void FocusOnRacers()
        {
            HareController hare = FindFirstObjectByType<HareController>();
            TortoiseController tortoise = FindFirstObjectByType<TortoiseController>();
            if (hare == null || tortoise == null) return;

            Vector3 center = (hare.transform.position + tortoise.transform.position) * 0.5f;
            Vector3 position = transform.position;
            position.x = center.x;
            position.z = center.z;
            transform.position = position;

            // 두 캐릭터와 이름 표식이 화면에 들어오도록 필요한 경우에만 조금 더 멀리 본다.
            Vector3 halfOffset = (hare.transform.position - tortoise.transform.position) * 0.5f;
            float aspect = Mathf.Max(0.1f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float requiredSize = Mathf.Max(
                Mathf.Abs(Vector3.Dot(halfOffset, transform.up)) + 6f,
                (Mathf.Abs(Vector3.Dot(halfOffset, transform.right)) + 6f) / aspect);
            float zoomMax = GetMaxZoomSize();
            prepCamera.Lens.OrthographicSize = Mathf.Clamp(
                Mathf.Max(prepCamera.Lens.OrthographicSize, requiredSize),
                Mathf.Min(minSize, zoomMax), zoomMax);
            MapPosition();
        }

        #region Landmine Method

        private void PlaceLandmine()
        {
            if (SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Left) == false) return;
            // 준비 완료 버튼이나 HUD를 클릭할 때 지뢰까지 설치되지 않게 한다.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            // 설치된 지뢰를 가리키고 있으면 겹쳐 설치하지 않는다.
            if (hoveredLandmine != null) return;
            
            Vector3 position = GetMouseGroundPosition();

            if (RaceManager.Instance.TryUseItem(ItemType.Landmine) == false) return;
            Instantiate(landminePrefab, position, Quaternion.identity);
            SoundManager.Play(SoundEffect.LandminePlace);
        }
        
        // 제자리에서 짧게 우클릭하면 가리키는 지뢰를 철거하고 개수를 돌려줌
        private void RemoveLandmine()
        {
            if (SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Right))
                rightClickStartPosition = SimpleInput.GetMousePosition();

            if (SimpleInput.GetMouseButtonUp(SimpleInput.MouseButton.Right) == false) return;
            if (hoveredLandmine == null) return;
            // 우클릭 드래그(맵 이동)였으면 철거하지 않는다.
            if (Vector2.Distance(rightClickStartPosition, SimpleInput.GetMousePosition()) > removeClickMaxMove) return;

            RaceManager.Instance.ReturnItem(ItemType.Landmine);
            Destroy(hoveredLandmine.gameObject);
            hoveredLandmine = null;
            SoundManager.Play(SoundEffect.LandminePlace);
        }
        
        private Vector3 GetMouseGroundPosition()
        {
            Vector2 mousePosition = SimpleInput.GetMousePosition();

            float mouseX = mousePosition.x / Screen.width;
            float mouseY = mousePosition.y / Screen.height;

            float halfHeight = prepCamera.Lens.OrthographicSize;
            float halfWidth = halfHeight * ((float)Screen.width / Screen.height);

            Vector3 position = transform.position;
            position.x += (mouseX - 0.5f) * halfWidth * 2f;
            position.z += (mouseY - 0.5f) * halfHeight * 2f;

            position.y = terrain.SampleHeight(position) + terrain.GetPosition().y;
            return position;
        }
        
        // 마우스 둘레에 있는 설치된 지뢰 중 가장 가까운 것을 찾음. 없으면 null
        private LandmineItem FindLandmineUnderMouse()
        {
            Vector3 position = GetMouseGroundPosition();
            Collider[] hits = Physics.OverlapSphere(position, landmineHoverRadius, ~0, QueryTriggerInteraction.Collide);

            LandmineItem closest = null;
            float closestDistance = float.MaxValue;
            foreach (Collider hit in hits)
            {
                LandmineItem landmine = hit.GetComponent<LandmineItem>();
                if (landmine == null) continue;

                float distance = (landmine.transform.position - position).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closest = landmine;
                closestDistance = distance;
            }
            return closest;
        }
        
        // 마우스 아래 지뢰를 붉게 강조. 대상이 바뀔 때만 켜고 끔
        private void UpdateHoveredLandmine()
        {
            LandmineItem target = CanEditLandmines ? FindLandmineUnderMouse() : null;
            if (target == hoveredLandmine) return;

            if (hoveredLandmine != null) hoveredLandmine.SetHighlight(false);
            hoveredLandmine = target;
            if (hoveredLandmine != null) hoveredLandmine.SetHighlight(true);
        }
        
        // 지뢰를 놓을 수 있을 때 마우스 위치에 지뢰를 프리뷰로 보여준다
        private void UpdateLandminePreview()
        {
            bool canShow = CanEditLandmines &&
                           RaceManager.Instance.GetItemCount(ItemType.Landmine) > 0 && // 지뢰가 1개 이상 남아야 함
                           hoveredLandmine == null; // 철거할 지뢰를 가리키는 중이면 숨김
            landminePreview.SetActive(canShow);
            if (canShow == false) return;
            
            landminePreview.transform.position = GetMouseGroundPosition();
        }

        #endregion

        private void UpdateZoom()
        {
            float scroll = SimpleInput.GetMouseScrollDelta();

            float size = prepCamera.Lens.OrthographicSize;
            size -= scroll * zoomSpeed;

            float zoomMax = GetMaxZoomSize();
            float zoomMin = Mathf.Min(minSize, zoomMax);

            prepCamera.Lens.OrthographicSize = Mathf.Clamp(size, zoomMin, zoomMax);
        }

        private float GetMaxZoomSize()
        {
            float aspect = (float)Screen.width / Screen.height;

            float mapWidth = mapMax.x - mapMin.x;
            float mapHeight = mapMax.y - mapMin.y;

            float terrainMaxSize = Mathf.Min(mapHeight * 0.5f, mapWidth / (2f * aspect));

            return Mathf.Min(maxSize, terrainMaxSize);
        }
        
        private void UpdateCameraMovement()
        {
            if (SimpleInput.GetMouseButton(SimpleInput.MouseButton.Right) == false) return;
            
            Vector2 delta = SimpleInput.GetMouseDelta();

            Vector3 position = transform.position;
            position.x -= delta.x * moveSpeed;
            position.z -= delta.y * moveSpeed;

            transform.position = position;
        }


        private void MapPosition()
        {
            float aspect = (float)Screen.width / Screen.height;
            float halfHeight = prepCamera.Lens.OrthographicSize;
            float halfWidth = halfHeight * aspect;

            Vector3 position = transform.position;

            position.x = Mathf.Clamp(position.x, mapMin.x + halfWidth, mapMax.x - halfWidth);
            position.z = Mathf.Clamp(position.z, mapMin.y + halfHeight, mapMax.y - halfHeight);

            transform.position = position;
        }
    }
}
