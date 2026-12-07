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
        
        #if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (sleepTree == null) return;
            UnityEditor.Handles.color = Color.red;
            UnityEditor.Handles.DrawWireDisc(sleepTree.position, Vector3.up, sleepRadius);
        }
        #endif
        
        private void MoveToSleep()
        {
            if (agent.pathPending) return;
            if (agent.remainingDistance <= agent.stoppingDistance)
            {
                SetHareMoving(0f);
                state = HareState.Sleeping;
                _ = Sleep();
            }
        }

        private async UniTaskVoid Sleep()
        {
            animator.SetBool(IsSleeping, true);
            RaceManager.Instance.NotifyHareSleeping();
            await UniTask.WaitForSeconds(Rule.WakeUpDuration, cancellationToken: destroyToken);
            animator.SetBool(IsSleeping, false);
            SetReturnStat();
        }
    }
}