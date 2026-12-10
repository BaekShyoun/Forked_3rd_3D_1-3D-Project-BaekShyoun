using Cysharp.Threading.Tasks;

namespace HareAndTortoise
{
    // 바나나 껍질로 미끄러지는 로직
    public partial class HareController
    {
        public bool TrySlip()
        {
            if (RaceManager.Instance.CanAttack == false) return false;
            switch (state)
            {
                case HareState.Sleeping or HareState.Attacked
                    or HareState.GettingUp:
                    return false;
                case HareState.ToGoal:
                    returnPos = agent.nextPosition;
                    break;
            }
            SetHareMoving(0f);
            state = HareState.Attacked;
            SoundManager.Play(SoundEffect.HareHit);
            _ = RecoverFromSlip();
            return true;
        }

        private async UniTaskVoid RecoverFromSlip()
        {
            animator.SetBool(IsSleeping,true);
            await UniTask.WaitForSeconds(Rule.WakeUpDuration,
                cancellationToken: destroyToken);
            animator.SetBool(IsSleeping, false);
            SetReturnStat();
        }
    }
}