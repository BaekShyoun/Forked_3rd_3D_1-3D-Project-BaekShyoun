using UnityEngine;

namespace HareAndTortoise
{
    // 경로 통과 확인과 스폰 배치
    public partial class TortoiseController
    {
        [Header("Stage1 Route Settings")]
        [SerializeField] private Transform outlineWaypoints;
        [SerializeField] private float checkpointRadius = 2f;
        [SerializeField] private int waypointIndex;
        
        public bool HasRoute => outlineWaypoints != null && outlineWaypoints.childCount > 0;
        public bool HasDoneRoute => HasRoute && waypointIndex >= outlineWaypoints.childCount;

        // 위치에서 가장 가까운 거북이 경로 위의 점. 경로가 없으면 위치 그대로
        public Vector3 GetNearestRoutePoint(Vector3 position) => WaypointPath.NearestPoint(outlineWaypoints, position);
        
        # region Stage1 전용 메서드

        public void PlaceAtSpawn(Transform spawnPoint)
        {
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            angleY=spawnPoint.eulerAngles.y;
            cameraPivot.rotation = Quaternion.Euler(angleX, angleY, 0f);
        }

        private void CheckStageRoute()
        {
            if (HasDoneRoute) return;
            Transform target = outlineWaypoints.GetChild(waypointIndex);
            Vector3 offset = transform.position - target.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= checkpointRadius * checkpointRadius)
            {
                waypointIndex++;
            }
        }
        
        # endregion
    }
}