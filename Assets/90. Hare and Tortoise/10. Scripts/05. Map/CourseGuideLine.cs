using Stage1Generated;
using UnityEngine;
using UnityEngine.Rendering;

namespace HareAndTortoise
{
    // Scene 뷰 전용 코스 가이드(Stage1CourseGizmo)의 좌표를 게임 화면에 선과 진행 방향 화살표로 보여준다.
    // Stage 1의 Hare Route(토끼), Tortoise Route(거북이)와 Tutorial C의 Hare Route에 붙인다. 준비 단계에서만 보인다.
    // 주의: 실제로 따라가는 것은 각 캐릭터의 경유지점(inlineWaypoints/outlineWaypoints)이다. 경유지점을 옮기면 가이드 좌표도 같이 맞춘다.
    [RequireComponent(typeof(Stage1CourseGizmo))]
    public class CourseGuideLine : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private float lineWidth = 0.3f;
        [SerializeField] private float heightOffset = 0.05f; // 가이드 좌표 높이(0.16)에 더해 지면에 묻히지 않게 띄운다.
        [Tooltip("순환 코스면 켠다(마지막 점과 첫 점을 잇는다). Tutorial C 같은 직선 코스는 끈다.")]
        [SerializeField] private bool closedLoop = true;

        [Header("Direction Arrows")]
        [SerializeField] private bool showArrows = true;
        [SerializeField] private int arrowCount = 12; // Scene 뷰 가이드와 같은 개수
        [SerializeField] private float arrowLength = 1.1f;
        [SerializeField] private float arrowHalfWidth = 0.4f;

        [Tooltip("경주 중에도 선을 표시한다. 캐릭터가 경로를 따라가는지 확인할 때만 켠다.")]
        [SerializeField] private bool showDuringRace;

        private LineRenderer[] lines;

        private void Awake()
        {
            Vector3[] points = GetComponent<Stage1CourseGizmo>().points;
            if (points == null || points.Length < 2)
            {
                lines = new LineRenderer[0];
                return;
            }

            Vector3[] world = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                world[i] = transform.TransformPoint(points[i]) + Vector3.up * heightOffset;

            int arrows = showArrows ? Mathf.Max(0, arrowCount) : 0;
            lines = new LineRenderer[1 + arrows];

            // 코스 선: 순환 코스면 마지막 점과 첫 점을 잇는다.
            lines[0] = CreateLine(gameObject);
            lines[0].loop = closedLoop;
            lines[0].positionCount = world.Length;
            lines[0].SetPositions(world);

            // 진행 방향 화살표(꺾쇠). 가이드 점 순서가 경주 진행 방향과 같다.
            // 직선 코스는 마지막 점 다음 구간이 없으므로 구간 수가 하나 적다.
            int segmentCount = closedLoop ? world.Length : world.Length - 1;
            int step = Mathf.Max(1, segmentCount / Mathf.Max(1, arrows));
            for (int a = 0; a < arrows; a++)
            {
                int i = (a * step) % segmentCount;
                Vector3 forward = world[(i + 1) % world.Length] - world[i];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                forward.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                Vector3 tip = world[i] + forward * (arrowLength * 0.6f);
                Vector3 back = tip - forward * arrowLength;

                var arrowObject = new GameObject($"Arrow {a:00}");
                arrowObject.transform.SetParent(transform, false);
                LineRenderer arrow = CreateLine(arrowObject);
                arrow.loop = false;
                arrow.positionCount = 3;
                arrow.SetPosition(0, back + side * arrowHalfWidth);
                arrow.SetPosition(1, tip);
                arrow.SetPosition(2, back - side * arrowHalfWidth);
                lines[1 + a] = arrow;
            }

            SetVisible(false);
        }

        private LineRenderer CreateLine(GameObject owner)
        {
            LineRenderer line = owner.GetComponent<LineRenderer>();
            if (line == null) line = owner.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = lineWidth;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (lineMaterial != null) line.sharedMaterial = lineMaterial;
            return line;
        }

        private void SetVisible(bool visible)
        {
            for (int i = 0; i < lines.Length; i++) lines[i].enabled = visible;
        }

        private void Update()
        {
            if (lines.Length == 0) return;
            // 함정 배치 판단용 정보이므로 경주가 시작되면 숨긴다.
            bool show = RaceManager.Instance != null &&
                        (RaceManager.Instance.IsPreParing || showDuringRace);
            if (lines[0].enabled != show) SetVisible(show);
        }
    }
}
