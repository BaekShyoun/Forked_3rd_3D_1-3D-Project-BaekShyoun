using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HareAndTortoise
{
    // 수면 관련 로직(범위 표시까지)
    public partial class HareController
    {
        [Header("Sleep Settings")]
        [SerializeField] private Transform sleepTree; // 토끼가 수면을 취할 나무 위치
        [SerializeField] private Transform sleepSpot; // 토끼가 실제로 잠드는 위치
        [SerializeField] private float sleepRadius = 3f; // 토끼가 자러 가기 위한 나무 중심의 반경
        private bool hasSlept; // 한 번 잠든 후 나무에서 무한으로 잠드는 것 방지
        private int sleepCount; // 잠들 때마다 1씩 늘림. 깨우는 타이머가 아직 자기 잠인지 확인하는 데 씀
        
        #if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (sleepTree == null) return;
            UnityEditor.Handles.color = Color.red;
            UnityEditor.Handles.DrawWireDisc(sleepTree.position, Vector3.up, sleepRadius);
        }
        #endif
        
        // 나무 아래 또는 수상한 당근까지 걸어간 뒤 잠든다.
        private void MoveToSleep()
        {
            // 먹으러 가던 당근이 없어졌으면 원래 자리로 돌아간다.
            // (is not null은 C# 참조만 보고, == null은 Unity에서 없어진 오브젝트도 null로 본다)
            if (targetCarrot is not null && targetCarrot == null)
            {
                targetCarrot = null;
                SetReturnStat();
                return;
            }

            if (agent.pathPending) return;
            if (agent.remainingDistance <= agent.stoppingDistance)
            {
                SetHareMoving(0f);
                state = HareState.Sleeping;
                _ = Sleep(targetCarrot != null ? targetCarrot.EatDuration : Rule.WakeUpDuration);
            }
        }

        private async UniTaskVoid Sleep(float duration)
        {
            int thisSleep = ++sleepCount;
            animator.SetBool(IsSleeping, true);
            RaceManager.Instance.NotifyHareSleeping();
            await UniTask.WaitForSeconds(duration, cancellationToken: destroyToken);

            // 자는 동안 맞았거나(상태가 바뀜), 그 뒤 다시 잠들었으면(번호가 바뀜) 이 타이머는 깨우지 않는다.
            if (state != HareState.Sleeping || thisSleep != sleepCount) return;

            animator.SetBool(IsSleeping, false);
            // 끝까지 먹은 당근만 없앤다. 맞아서 깬 경우 당근은 남는다.
            if (targetCarrot != null) targetCarrot.Consume();
            targetCarrot = null;
            SetReturnStat();
        }
    }
}