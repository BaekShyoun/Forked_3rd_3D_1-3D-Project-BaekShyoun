using System.Collections.Generic;
using Study.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HareAndTortoise
{
    // 준비 단계에서 설치 아이템을 고르고, 놓고, 철거한다.
    // 마우스가 가리키는 땅 위치는 같은 오브젝트의 PrepCameraController에서 받는다.
    [RequireComponent(typeof(PrepCameraController))]
    public class ItemPlacementController : MonoBehaviour
    {
        [Header("Place Items")]
        [SerializeField] private GameObject landminePrefab;
        [SerializeField] private GameObject landminePreviewPrefab;
        [SerializeField] private GameObject bananaPeelPrefab;
        [SerializeField] private GameObject bananaPeelPreviewPrefab;
        [SerializeField] private GameObject carrotPrefab;
        [SerializeField] private GameObject carrotPreviewPrefab;
        [SerializeField] private GameObject pendulumPrefab;
        [SerializeField] private GameObject pendulumPreviewPrefab;
        [SerializeField] private float itemHoverRadius = 0.3f;
        [SerializeField] private float removeClickMaxMove = 5f;

        [Header("Place Check")]
        [SerializeField] private Material invalidPreviewMaterial;       // 설치할 수 없을 때 미리보기 재질(빨강)
        [SerializeField] private Vector3 pendulumCheckHalfSize = new Vector3(3.8f, 2f, 1.2f); // 진자 둘레 겹침 검사 상자 반 크기(진자 기준: 좌우·높이·코스 방향)
        [SerializeField] private float racerClearance = 5f;             // 출발선의 토끼·거북이에서 이만큼 안에는 진자 설치 금지

        private PrepCameraController prepCamera;
        private HareController hare;
        private TortoiseController tortoise;
        // 미리보기 렌더러와 원래 재질. 설치할 수 없을 때 빨강으로 바꿨다가 되돌린다.
        private readonly Dictionary<GameObject, (Renderer[] renderers, Material[] materials)> previewRenderers = new();
        private GameObject landminePreview;
        private GameObject bananaPeelPreview;
        private GameObject carrotPreview;
        private GameObject pendulumPreview;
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
            prepCamera = GetComponent<PrepCameraController>();

            landminePreview = CreatePreview(landminePreviewPrefab);
            bananaPeelPreview = CreatePreview(bananaPeelPreviewPrefab);
            carrotPreview = CreatePreview(carrotPreviewPrefab);
            pendulumPreview = CreatePreview(pendulumPreviewPrefab);
        }

        private void Start()
        {
            hare = FindFirstObjectByType<HareController>();
            tortoise = FindFirstObjectByType<TortoiseController>();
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
            HandlePlaceItemInput();
            PlaceItem();
            RemoveItem();
        }

        #region Place Item Method

        // 미리보기를 한 번만 만들어 숨겨 둔다. 프리팹이 연결되지 않은 씬(바나나 없는 튜토리얼)에서는 null
        private GameObject CreatePreview(GameObject prefab)
        {
            if (prefab == null) return null;
            GameObject preview = Instantiate(prefab);
            preview.SetActive(false);

            Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
            Material[] materials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) materials[i] = renderers[i].sharedMaterial;
            previewRenderers[preview] = (renderers, materials);
            return preview;
        }

        // 설치 아이템 종류 → 설치할 프리팹. 설치형이 아니면 null
        private GameObject GetPlacePrefab(ItemType item) => item switch
        {
            ItemType.Landmine => landminePrefab,
            ItemType.BananaPeel => bananaPeelPrefab,
            ItemType.Carrot => carrotPrefab,
            ItemType.Pendulum => pendulumPrefab,
            _ => null,
        };

        // 설치 아이템 종류 → 만들어 둔 미리보기. 없으면 null
        private GameObject GetPreview(ItemType item) => item switch
        {
            ItemType.Landmine => landminePreview,
            ItemType.BananaPeel => bananaPeelPreview,
            ItemType.Carrot => carrotPreview,
            ItemType.Pendulum => pendulumPreview,
            _ => null,
        };

        // 설치할 위치. 진자는 마우스에서 가장 가까운 코스 가운데(토끼·거북이 경로의 중간)로 붙인다.
        private Vector3 GetPlacePosition(ItemType item)
        {
            Vector3 mouse = prepCamera.GetMouseGroundPosition();
            if (item != ItemType.Pendulum || hare == null || hare.HasRoute == false) return mouse;

            Vector3 center = hare.GetNearestRoutePoint(mouse);
            if (tortoise != null && tortoise.HasRoute)
                center = (center + tortoise.GetNearestRoutePoint(mouse)) * 0.5f;
            return prepCamera.SnapToGround(center);
        }

        // 진자는 코스 방향을 앞(+Z)으로 놓아 코스를 가로질러 흔들리게, 나머지는 회전 없이
        private Quaternion GetPlaceRotation(ItemType item, Vector3 position)
        {
            if (item != ItemType.Pendulum || hare == null) return Quaternion.identity;
            return Quaternion.LookRotation(hare.GetRouteDirection(position));
        }

        // 그 자리에 설치할 수 있는지. 지금은 진자만 검사한다(지뢰·바나나·당근은 어디든 설치).
        // 진자: 출발선의 토끼·거북이 근처 금지, 진자 둘레 상자 안에 다른 설치 아이템(진자 포함)이 있으면 금지
        private bool CanPlace(ItemType item, Vector3 position, Quaternion rotation)
        {
            if (item != ItemType.Pendulum) return true;

            if (IsNear(hare, position) || IsNear(tortoise, position)) return false;

            Vector3 boxCenter = position + rotation * new Vector3(0f, pendulumCheckHalfSize.y, 0f);
            Collider[] hits = Physics.OverlapBox(boxCenter, pendulumCheckHalfSize, rotation, ~0, QueryTriggerInteraction.Collide);
            foreach (Collider hit in hits)
            {
                if (hit.GetComponent<PlaceableItem>() != null) return false;
            }
            return true;
        }

        private bool IsNear(Component racer, Vector3 position)
        {
            if (racer == null) return false;
            Vector3 offset = racer.transform.position - position;
            offset.y = 0f;
            return offset.sqrMagnitude < racerClearance * racerClearance;
        }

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

            Vector3 position = GetPlacePosition(selectedPlaceItem);
            Quaternion rotation = GetPlaceRotation(selectedPlaceItem, position);
            // 설치할 수 없는 자리면 개수를 쓰지 않고 "사용 불가" 소리만
            if (CanPlace(selectedPlaceItem, position, rotation) == false)
            {
                SoundManager.Play(SoundEffect.ItemUnavailable);
                return;
            }

            if (RaceManager.Instance.TryUseItem(selectedPlaceItem) == false) return;
            GameObject placed = Instantiate(prefab, position, rotation);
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

        // 마우스 둘레에 있는 설치 아이템 중 가장 가까운 것을 찾음. 없으면 null
        private PlaceableItem FindItemUnderMouse()
        {
            Vector3 position = prepCamera.GetMouseGroundPosition();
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
            ShowPreview(ItemType.Pendulum, canShow);
        }

        // 보여 줄 수 있는 상황이면서 지금 고른 아이템일 때만 그 미리보기를 켬
        private void ShowPreview(ItemType item, bool canShow)
        {
            GameObject preview = GetPreview(item);
            if (preview == null) return;

            bool isOn = canShow && item == selectedPlaceItem;
            preview.SetActive(isOn);
            if (isOn == false) return;
            Vector3 position = GetPlacePosition(item);
            Quaternion rotation = GetPlaceRotation(item, position);
            preview.transform.SetPositionAndRotation(position, rotation);
            SetPreviewValid(preview, CanPlace(item, position, rotation));
        }

        // 설치할 수 있으면 원래 재질(민트), 없으면 빨강
        private void SetPreviewValid(GameObject preview, bool isValid)
        {
            if (invalidPreviewMaterial == null) return;
            if (previewRenderers.TryGetValue(preview, out var entry) == false) return;
            for (int i = 0; i < entry.renderers.Length; i++)
                entry.renderers[i].sharedMaterial = isValid ? entry.materials[i] : invalidPreviewMaterial;
        }

        #endregion
    }
}
