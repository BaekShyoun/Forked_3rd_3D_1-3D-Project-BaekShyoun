using Stage1Generated;
using UnityEngine;
using UnityEngine.Rendering;

namespace HareAndTortoise
{
    // Scene 뷰 전용 코스 가이드(Stage1CourseGizmo)의 좌표를 게임 화면에 선으로 보여준다.
    // 토끼 인코스 가이드(Inline - Cyan)에 붙인다. 준비 단계에서만 보인다.
    // 주의: 토끼가 실제로 따라가는 것은 HareController의 inlineWaypoints다. 경유지점을 옮기면 가이드 좌표도 같이 맞춘다.
    [RequireComponent(typeof(Stage1CourseGizmo))]
    public class HareRouteLine : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private float lineWidth = 0.3f;
        [SerializeField] private float heightOffset = 0.05f; // 가이드 좌표 높이(0.16)에 더해 지면에 묻히지 않게 띄운다.
        [Tooltip("경주 중에도 선을 표시한다. 토끼가 경로를 따라가는지 확인할 때만 켠다.")]
        [SerializeField] private bool showDuringRace;

        private LineRenderer line;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            if (line == null) line = gameObject.AddComponent<LineRenderer>();

            line.useWorldSpace = true;
            line.loop = true; // 가이드는 닫힌 코스다.
            line.widthMultiplier = lineWidth;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (lineMaterial != null) line.sharedMaterial = lineMaterial;

            BuildRoute(GetComponent<Stage1CourseGizmo>().points);
            line.enabled = false;
        }

        private void BuildRoute(Vector3[] points)
        {
            if (points == null)
            {
                line.positionCount = 0;
                return;
            }

            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++)
                line.SetPosition(i, transform.TransformPoint(points[i]) + Vector3.up * heightOffset);
        }

        private void Update()
        {
            // 함정 배치 판단용 정보이므로 경주가 시작되면 숨긴다.
            bool show = RaceManager.Instance != null &&
                        (RaceManager.Instance.IsPreParing || showDuringRace);
            if (line.enabled != show) line.enabled = show;
        }
    }
}
