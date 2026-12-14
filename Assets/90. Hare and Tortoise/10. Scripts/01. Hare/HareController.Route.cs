using UnityEngine;
using UnityEngine.AI;

namespace HareAndTortoise
{
    // 토끼 이동 관련 로직
    public partial class HareController
    {
        [Header("Goal Settings")]
        [SerializeField] private Transform goalPoint; // 토끼의 목표 지점

        [Header("Route Settings")]
        [SerializeField] private Transform inlineWaypoints; // 인라인 경유지점
        private int waypointIndex; // 앞으로 향할 경유지점 번호

        public bool HasRoute => inlineWaypoints != null && inlineWaypoints.childCount > 0;
        public bool HasDoneRoute => HasRoute && waypointIndex >= inlineWaypoints.childCount;

        // 위치에서 가장 가까운 토끼 경로 위의 점. 경로가 없으면 위치 그대로
        public Vector3 GetNearestRoutePoint(Vector3 position) => WaypointPath.NearestPoint(inlineWaypoints, position);
        
        // 마지막 경유지로 향하는 도중 날아가 결승선을 넘어도 골인을 인정한다.
        public bool CanFinishInFlight 
            => IsInFlight && HasRoute && waypointIndex >= inlineWaypoints.childCount - 1;
        
        private void MoveToGoal()
        {
            if(HasRoute)
            {
                FollowStageRoute();
                return;
            }
            SetHareMoving(Rule.HareSpeed);
            if (agent.pathPending) return;
            if (agent.hasPath == false || (agent.destination - goalPoint.position).sqrMagnitude > 0.01f)
            {
                agent.SetDestination(goalPoint.position);
            }
            
            if (RaceManager.Instance.CanSleep == false) return;
            // 원형 범위 검사
            Vector3 offset = transform.position - sleepTree.position;
            offset.y = 0;

            if (hasSlept == false && offset.magnitude <= sleepRadius)
            {
                returnPos = transform.position;
                hasSlept = true;
                agent.SetDestination(sleepSpot.position);
                state = HareState.ToSleep;
            }
        }
        
        private void SetReturnStat()
        {
            SetHareMoving(Rule.HareSpeed);
            state = HareState.Returning;
        }

        private void ReturnToTrack()
        {
            agent.SetDestination(returnPos);

            if (agent.pathPending) return;

            if (Vector3.Distance(transform.position, returnPos) > 0.2f) return;
            
            state = HareState.ToGoal;
        }
        
        # region 경유지점 경로 (경유지점이 연결된 씬: Stage 1, Tutorial C)

        public void PlaceAtSpawn(Transform spawnPoint)
        {
            if (NavMesh.SamplePosition(spawnPoint.position, out NavMeshHit hit, 1f, agent.areaMask) == false)
                return;
            if (agent.Warp(hit.position) == false) return;
            transform.rotation = spawnPoint.rotation;
        }

        private void FollowStageRoute()
        {
            SetHareMoving(Rule.HareSpeed);
            if (agent.pathPending) return;
            Transform target = waypointIndex < inlineWaypoints.childCount
                ? inlineWaypoints.GetChild(waypointIndex)
                : goalPoint;
            Vector3 offset = transform.position - target.position;
            offset.y = 0f;
            if (waypointIndex < inlineWaypoints.childCount && offset.sqrMagnitude <= 0.25f * 0.25f)
            {
                waypointIndex++;
                return;
            }

            if (agent.hasPath == false || (agent.destination - target.position).sqrMagnitude > 0.01f)
                agent.SetDestination(target.position);
        }

        // 착지 위치에서 가장 가까운 경유지점 번호를 찾는다
        // 경유 지점이 없으면 -1을 돌려준다.(returnPos가 맞은 자리 그대로 남아 그곳으로 복귀)
        private int FindReturnWaypointIndex(Vector3 landedPosition)
        {
            if (inlineWaypoints == null || inlineWaypoints.childCount == 0) return -1;
            int maxIndex
                = Mathf.Min(waypointIndex + Rule.ReturnSearchRange, inlineWaypoints.childCount - 1);
            int minIndex = Mathf.Max(0, waypointIndex - Rule.ReturnSearchRange);
            int bestIndex = -1;
            float bestSqrDistance = float.MaxValue;
            // float 값의 최댓값. 최솟값을 찾기 위해 일단 가장 큰 값으로 시작
            for (int i = minIndex; i <= maxIndex; i++)
            {
                Vector3 offset = inlineWaypoints.GetChild(i).position - landedPosition;
                offset.y = 0f;
                if (offset.sqrMagnitude < bestSqrDistance)
                {
                    bestSqrDistance = offset.sqrMagnitude;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        // 착지 위치에서 가장 가까운 경유 지점을 목표로 정함
        // 성공시 returnPos와 waypointIndex를 가까운 경유지점으로 바꾼다.
        // 실패시 기존대로 맞은 자리로 복귀
        private bool TrySetReturnWaypoint(Vector3 landedPosition)
        {
            int index = FindReturnWaypointIndex(landedPosition);
            if (index < 0) return false;
            Vector3 waypointPosition = inlineWaypoints.GetChild(index).position;
            if (NavMesh.SamplePosition(waypointPosition,
                    out NavMeshHit hit, 1f, agent.areaMask) == false) return false;
            waypointIndex = index;
            returnPos = hit.position;
            return true;
        }
        
        public Vector3 GetRouteDirection(Vector3 position)
        {
            if (HasRoute == false) return Vector3.forward;
            int nearest = FindNearestWaypointIndex(position);
            int last = inlineWaypoints.childCount - 1;
            Vector3 previous =
                inlineWaypoints.GetChild(Mathf.Max(nearest - 1, 0)).position;
            Vector3 next =
                inlineWaypoints.GetChild(Mathf.Min(nearest + 1, last)).position;
            Vector3 direction = next - previous;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f 
                ? direction.normalized : Vector3.forward;
        }

        private int FindNearestWaypointIndex(Vector3 position)
        {
            int nearest = 0;
            float nearestSqrDistance = float.MaxValue;
            for (int i = 0; i < inlineWaypoints.childCount; i++)
            {
                Vector3 offset = inlineWaypoints.GetChild(i).position - position;
                offset.y = 0f;
                if (offset.sqrMagnitude >= nearestSqrDistance) continue;
                nearestSqrDistance = offset.sqrMagnitude;
                nearest = i;
            }
            return nearest;
        }
        
        # endregion
    }
}