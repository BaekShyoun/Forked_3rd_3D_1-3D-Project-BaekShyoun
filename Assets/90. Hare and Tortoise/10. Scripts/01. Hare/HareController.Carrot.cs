using UnityEngine;
using UnityEngine.AI;

namespace HareAndTortoise
{
    // 수상한 당근: 유인되어 걸어가 먹고 잠들기(ToSleep → Sleeping 재사용), 직접 맞으면 그 자리에서 잠들기
    public partial class HareController
    {
        // 먹으러 가는 중이거나 먹고 자는 중인 당근. 나무 낮잠이면 null
        private CarrotItem targetCarrot;
        private NavMeshPath carrotPath;

        // 달리는 중 유인 범위 안에 효과가 켜진 당근이 있으면 그쪽으로 간다.
        private bool TryLureToCarrot()
        {
            if (RaceManager.Instance.CanAttack == false) return false;
            if (CarrotItem.ActiveCarrots.Count == 0) return false;

            CarrotItem nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (CarrotItem carrot in CarrotItem.ActiveCarrots)
            {
                Vector3 offset = carrot.transform.position - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance > carrot.LureRadius || distance >= nearestDistance) continue;
                nearest = carrot;
                nearestDistance = distance;
            }
            if (nearest == null) return false;

            // 걸어서 갈 수 없는 곳(NavMesh 밖, 막힌 곳)의 당근은 무시한다.
            if (NavMesh.SamplePosition(nearest.transform.position, out NavMeshHit hit, 1f, NavMesh.AllAreas) == false)
                return false;
            carrotPath ??= new NavMeshPath();
            if (agent.CalculatePath(hit.position, carrotPath) == false ||
                carrotPath.status != NavMeshPathStatus.PathComplete) return false;

            returnPos = agent.nextPosition;
            targetCarrot = nearest;
            SetHareMoving(Rule.HareSpeed);
            agent.SetPath(carrotPath);
            state = HareState.ToSleep;
            return true;
        }

        // 던진 당근에 직접 맞았을 때. 잠들었으면 true(당근은 받아먹어 없어짐)
        public bool TryEatCarrot(float eatDuration)
        {
            if (RaceManager.Instance.CanAttack == false) return false;
            switch (state)
            {
                case HareState.Sleeping or HareState.Attacked or HareState.GettingUp:
                    return false;
                case HareState.ToGoal:
                    returnPos = agent.nextPosition;
                    break;
            }

            // 다른 당근으로 가던 중이었다면 그 당근은 그대로 둔다.
            targetCarrot = null;
            SetHareMoving(0f);
            state = HareState.Sleeping;
            _ = Sleep(eatDuration);
            return true;
        }

        // 맞아서 먹다 말았을 때: 당근은 남겨 두고 잊는다.
        private void ReleaseCarrot()
        {
            targetCarrot = null;
        }
    }
}
