using UnityEngine;

namespace HareAndTortoise
{
    // 경유지점 부모(자식 순서 = 진행 순서)를 이은 꺾은선 계산
    public static class WaypointPath
    {
        // 위치에서 가장 가까운 꺾은선 위의 점(높이 무시하고 수평으로 비교). 경유지점이 없으면 위치 그대로
        // 마지막 점과 첫 점은 잇지 않는다(Tutorial C처럼 열린 코스도 있어서).
        public static Vector3 NearestPoint(Transform waypoints, Vector3 position)
        {
            if (waypoints == null || waypoints.childCount == 0) return position;
            if (waypoints.childCount == 1) return waypoints.GetChild(0).position;

            Vector3 best = waypoints.GetChild(0).position;
            float bestSqrDistance = float.MaxValue;
            for (int i = 0; i < waypoints.childCount - 1; i++)
            {
                Vector3 point = NearestPointOnSegment(waypoints.GetChild(i).position, waypoints.GetChild(i + 1).position, position);
                Vector3 offset = point - position;
                offset.y = 0f;
                if (offset.sqrMagnitude >= bestSqrDistance) continue;
                bestSqrDistance = offset.sqrMagnitude;
                best = point;
            }
            return best;
        }

        // 선분 from-to 위에서 위치와 가장 가까운 점(수평 기준)
        private static Vector3 NearestPointOnSegment(Vector3 from, Vector3 to, Vector3 position)
        {
            Vector3 segment = to - from;
            Vector3 flatSegment = new Vector3(segment.x, 0f, segment.z);
            float sqrLength = flatSegment.sqrMagnitude;
            if (sqrLength < 0.0001f) return from;

            Vector3 flatOffset = new Vector3(position.x - from.x, 0f, position.z - from.z);
            float t = Mathf.Clamp01(Vector3.Dot(flatOffset, flatSegment) / sqrLength);
            return from + segment * t;
        }
    }
}
