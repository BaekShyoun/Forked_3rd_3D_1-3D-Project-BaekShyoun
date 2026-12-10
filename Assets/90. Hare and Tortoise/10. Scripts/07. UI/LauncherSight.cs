using TMPro;
using UnityEngine;

namespace HareAndTortoise
{
    // 유탄 발사기 사다리 조준선. 착탄 지점의 화면 위치에 마름모와 거리 글자를 둔다.
    // 착탄 지점이 화면 밖이면 가장자리에 붙여 흐리게 보여 준다.
    public class LauncherSight : MonoBehaviour
    {
        [SerializeField] private RectTransform rangeDot;
        [SerializeField] private TMP_Text rangeText;
        [SerializeField] private CanvasGroup rangeGroup;
        [SerializeField] private Vector2 edgeMargin = new Vector2(120f, 40f);
        [SerializeField] private float offscreenAlpha = 0.45f;
        private Camera viewCamera;
        private Canvas canvas;

        public void Show(bool hasLanding, Vector3 landingPoint, float distance)
        {
            if (gameObject.activeSelf == false) gameObject.SetActive(true);
            if (viewCamera == null) viewCamera = Camera.main;
            if (canvas == null) canvas = GetComponentInParent<Canvas>();

            Vector3 screen = viewCamera.WorldToScreenPoint(landingPoint);
            bool visible = hasLanding && screen.z > 0f;
            if (rangeDot.gameObject.activeSelf != visible) rangeDot.gameObject.SetActive(visible);
            if (visible == false) return;

            // 화면 밖이면 가장자리 안쪽으로 붙인다. 여백은 UI 단위라 캔버스 배율을 곱해 픽셀로 바꾼다.
            Vector2 margin = edgeMargin * canvas.scaleFactor;
            Vector2 clamped = new Vector2(
                Mathf.Clamp(screen.x, margin.x, Screen.width - margin.x),
                Mathf.Clamp(screen.y, margin.y, Screen.height - margin.y));
            bool isOffscreen = clamped.x != screen.x || clamped.y != screen.y;
            rangeGroup.alpha = isOffscreen ? offscreenAlpha : 1f;

            RectTransform area = (RectTransform)rangeDot.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, clamped, null, out Vector2 local);
            rangeDot.localPosition = local;
            rangeText.text = $"{distance:0}m";
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
