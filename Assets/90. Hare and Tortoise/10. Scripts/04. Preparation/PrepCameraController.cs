using Study.Utilities;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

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
        [SerializeField] private GameObject bananaPeelPrefab;
        [SerializeField] private GameObject bananaPeelPreviewPrefab;
        [SerializeField] private GameObject carrotPrefab;
        [SerializeField] private GameObject carrotPreviewPrefab;
        [SerializeField] private float itemHoverRadius = 0.3f;
        [SerializeField] private float removeClickMaxMove = 5f;
        private Vector2 mapMin;
        private Vector2 mapMax;

        private CinemachineCamera prepCamera;
        private GameObject landminePreview;
        private GameObject bananaPeelPreview;
        private GameObject carrotPreview;
        private PlaceableItem hoveredItem;
        // 준비 단계 아이템 바의 칸 순서대로 놓인 설치 아이템
        private List<ItemType> placeItems;
        // 준비 단계에서 지금 고른 설치 아이템
        private ItemType selectedPlaceItem = ItemType.Landmine;
        // 우클릭을 누른 순간의 마우스 화면 위치. 뗄 때 비교해서 클릭인지 드래그인지 가림
        private Vector2 rightClickStartPosition;
        
        // 설치 아이템을 놓거나 철거할 수 있는 상태: 일시정지 아님 + 준비 단계 + 마우스가 UI 위가 아님
        private bool CanEditItems =>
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

            landminePreview = CreatePreview(landminePreviewPrefab);
            bananaPeelPreview = CreatePreview(bananaPeelPreviewPrefab);
            carrotPreview = CreatePreview(carrotPreviewPrefab);
        }

        private void Start()
        {
            // 처음에는 아이템 바의 첫 칸을 고른 상태로 시작
            placeItems = RaceManager.Instance.GetSlotItems(ItemPhase.Preparation);
            if (placeItems.Count > 0) selectedPlaceItem = placeItems[0];
            RaceManager.Instance.ItemUI.ShowSelectedItem(ItemPhase.Preparation, selectedPlaceItem);
        }
        
        private void Update()
        {
            UpdateHoveredItem();
            UpdateItemPreview();
            if (PauseController.IsPaused) return;
            if (RaceManager.Instance.IsPreParing == false) return;
            UpdateZoom();
            UpdateCameraMovement();
            MapPosition();
            HandlePlaceItemInput();
            PlaceItem();
            RemoveItem();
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

        #region Place Item Method

        // 미리보기를 한 번만 만들어 숨겨 둔다. 프리팹이 연결되지 않은 씬(바나나 없는 튜토리얼)에서는 null
        private GameObject CreatePreview(GameObject prefab)
        {
            if (prefab == null) return null;
            GameObject preview = Instantiate(prefab);
            preview.SetActive(false);
            return preview;
        }
        
        // 설치 아이템 종류 → 설치할 프리팹. 설치형이 아니면 null
        private GameObject GetPlacePrefab(ItemType item) => item switch
        {
            ItemType.Landmine => landminePrefab,
            ItemType.BananaPeel => bananaPeelPrefab,
            ItemType.Carrot => carrotPrefab,
            _ => null,
        };

        // 설치 아이템 종류 → 만들어 둔 미리보기. 없으면 null
        private GameObject GetPreview(ItemType item) => item switch
        {
            ItemType.Landmine => landminePreview,
            ItemType.BananaPeel => bananaPeelPreview,
            ItemType.Carrot => carrotPreview,
            _ => null,
        };
        
        // 설치 아이템을 고른다. 이 스테이지에서 쓸 수 없거나 남은 개수가 0이면 "사용 불가" 소리만
        private void SelectPlaceItem(ItemType item)
        {
            if (item == selectedPlaceItem) return;
            if (RaceManager.Instance.GetItemCount(item) <= 0)
            {
                SoundManager.Play(SoundEffect.ItemUnavailable);
                return;
            }
            selectedPlaceItem = item;
            RaceManager.Instance.ItemUI.ShowSelectedItem(ItemPhase.Preparation, item);
            SoundManager.Play(SoundEffect.UIClick);
        }

        // 칸 번호 키(1~9, 0)로 아이템 바의 그 칸 아이템을 고른다. 자물쇠 칸이면 무시
        private void HandlePlaceItemInput()
        {
            int slot = ItemSlotOrder.GetPressedSlot();
            if (slot < 0 || slot >= placeItems.Count) return;
            SelectPlaceItem(placeItems[slot]);
        }
        
        // 좌클릭한 땅 위치에 고른 아이템을 설치하고 개수를 하나 줄임
        private void PlaceItem()
        {
            if (SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Left) == false) return;
            // 준비 완료 버튼이나 HUD를 클릭할 때 아이템까지 설치되지 않게 한다.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            // 설치된 아이템을 가리키고 있으면 겹쳐 설치하지 않는다.
            if (hoveredItem != null) return;
            
            GameObject prefab = GetPlacePrefab(selectedPlaceItem);
            if (prefab == null) return;
            
            Vector3 position = GetMouseGroundPosition();

            if (RaceManager.Instance.TryUseItem(selectedPlaceItem) == false) return;
            GameObject placed = Instantiate(prefab, position, Quaternion.identity);
            // 수상한 당근은 던질 때와 같은 프리팹이라, 설치하면 바로 효과를 켠다.
            if (placed.TryGetComponent(out CarrotItem carrot)) carrot.Activate();
            SoundManager.Play(SoundEffect.LandminePlace);
        }
        
        // 제자리에서 짧게 우클릭하면 가리키는 설치 아이템을 철거하고 그 종류의 개수를 돌려줌
        private void RemoveItem()
        {
            if (SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Right))
                rightClickStartPosition = SimpleInput.GetMousePosition();

            if (SimpleInput.GetMouseButtonUp(SimpleInput.MouseButton.Right) == false) return;
            if (hoveredItem == null) return;
            // 우클릭 드래그(맵 이동)였으면 철거하지 않는다.
            if (Vector2.Distance(rightClickStartPosition, SimpleInput.GetMousePosition()) > removeClickMaxMove) return;

            RaceManager.Instance.ReturnItem(hoveredItem.Type);
            Destroy(hoveredItem.gameObject);
            hoveredItem = null;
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
        
        // 마우스 둘레에 있는 설치 아이템 중 가장 가까운 것을 찾음. 없으면 null
        private PlaceableItem FindItemUnderMouse()
        {
            Vector3 position = GetMouseGroundPosition();
            Collider[] hits = Physics.OverlapSphere(position, itemHoverRadius, ~0, QueryTriggerInteraction.Collide);

            PlaceableItem closest = null;
            float closestDistance = float.MaxValue;
            foreach (Collider hit in hits)
            {
                PlaceableItem item = hit.GetComponent<PlaceableItem>();
                if (item == null) continue;

                float distance = (item.transform.position - position).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closest = item;
                closestDistance = distance;
            }
            return closest;
        }
        
        // 마우스 아래 설치 아이템을 붉게 강조. 대상이 바뀔 때만 켜고 끔
        private void UpdateHoveredItem()
        {
            PlaceableItem target = CanEditItems ? FindItemUnderMouse() : null;
            if (target == hoveredItem) return;

            if (hoveredItem != null) hoveredItem.SetHighlight(false);
            hoveredItem = target;
            if (hoveredItem != null) hoveredItem.SetHighlight(true);
        }
        
        // 설치할 수 있을 때 고른 아이템의 미리보기만 마우스 위치에 보여 준다
        private void UpdateItemPreview()
        {
            bool canShow = CanEditItems &&
                           RaceManager.Instance.GetItemCount(selectedPlaceItem) > 0 && // 고른 아이템이 1개 이상 남아야 함
                           hoveredItem == null; // 철거할 아이템을 가리키는 중이면 숨김
            
            ShowPreview(ItemType.Landmine, canShow);
            ShowPreview(ItemType.BananaPeel, canShow);
            ShowPreview(ItemType.Carrot, canShow);
        }
        
        // 보여 줄 수 있는 상황이면서 지금 고른 아이템일 때만 그 미리보기를 켬
        private void ShowPreview(ItemType item, bool canShow)
        {
            GameObject preview = GetPreview(item);
            if (preview == null) return;

            bool isOn = canShow && item == selectedPlaceItem;
            preview.SetActive(isOn);
            if (isOn) preview.transform.position = GetMouseGroundPosition();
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
