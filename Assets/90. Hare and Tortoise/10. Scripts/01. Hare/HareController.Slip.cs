using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HareAndTortoise
{
    // 바나나 껍질로 미끄러지는 로직
    public partial class HareController
    {
        [Header("Slip Settings")]
        [SerializeField] private float slipMomentum = 1f; // 달리던 속도를 몇 배로 이어받을지
        [SerializeField] private float slipLegPull = 4f; // 발을 앞으로 잡아당기는 속도
        [SerializeField] private float slipLegLift = 2f; // 발을 위로 띄우는 속도
        [SerializeField] private float slipBackSpin = 5f; // 상체가 뒤로 넘어가는 회전
        [SerializeField] private float slipSlideBoost = 1.3f; // 미끄러지기 시작하는 속도(달리던 속도의 배율)
        [SerializeField] private float slipSlideTime = 1f; // 미끄러지는 시간. 이 동안 속도가 0까지 부드럽게 줄어듦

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

            // 멈추기 전에 달리던 속도를 기억해 둔다
            Vector3 runVelocity = agent.enabled ? agent.velocity : Vector3.zero;

            SetHareMoving(0f);
            state = HareState.Attacked;
            SoundManager.Play(SoundEffect.HareHit);

            // 래그돌이 없는 토끼(Tutorial A·B)는 쓰러지는 애니메이션으로 대신한다
            if (ragdollBodies.Length == 0)
            {
                _ = RecoverFromSlip();
                return true;
            }

            agent.enabled = false;
            rootBody.isKinematic = true;
            Vector3 forward = GetSlipForward(runVelocity);
            TripRagdoll(runVelocity, forward);
            _ = SlideRagdoll(forward, runVelocity.magnitude);
            _ = RecoverFromRagdoll();
            return true;
        }

        // 달리던 방향(수평). 서 있었으면 토끼가 보는 방향
        private Vector3 GetSlipForward(Vector3 runVelocity)
        {
            Vector3 forward = runVelocity;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = transform.forward;
                forward.y = 0f;
            }
            return forward.normalized;
        }

        // 넘어진 뒤 잠깐 바닥 위를 앞으로 미끄러진다.
        // 골반의 앞쪽 속도가 목표보다 느리면 모자란 만큼을 모든 뼈에 똑같이 더해서,
        // 넘어지는 회전(머리는 뒤, 발은 앞)은 그대로 두고 몸 전체만 밀어 준다.
        private async UniTaskVoid SlideRagdoll(Vector3 forward, float runSpeed)
        {
            float startSpeed = runSpeed * slipSlideBoost;
            float elapsed = 0f;
            while (elapsed < slipSlideTime && state == HareState.Attacked)
            {
                await UniTask.WaitForFixedUpdate(cancellationToken: destroyToken);
                elapsed += Time.fixedDeltaTime;

                // 처음에 빠르고 끝으로 갈수록 천천히 멈춤
                float remain = 1f - Mathf.Clamp01(elapsed / slipSlideTime);
                float targetSpeed = startSpeed * remain * remain;

                float hipsSpeed = Vector3.Dot(ragdollHips.linearVelocity, forward);
                if (hipsSpeed >= targetSpeed) continue;

                Vector3 push = forward * (targetSpeed - hipsSpeed);
                for (int i = 0; i < ragdollBodies.Length; i++)
                    ragdollBodies[i].linearVelocity += push;
            }
        }

        // 래그돌을 켜고 다리를 앞으로 잡아당겨 뒤로 맥없이 넘어지게 한다.
        // 비행이 아니므로 IsInFlight는 켜지 않는다(토끼 비행 카메라로 바뀌지 않음).
        private void TripRagdoll(Vector3 runVelocity, Vector3 forward)
        {
            // 래그돌을 켜기 전 자세로 다리 높이를 잰다(골반 아래로 내려간 정도)
            float hipsY = ragdollHips.transform.position.y;
            float lowestY = hipsY;
            for (int i = 0; i < ragdollBodies.Length; i++)
                lowestY = Mathf.Min(lowestY, ragdollBodies[i].transform.position.y);
            float legLength = Mathf.Max(0.01f, hipsY - lowestY);

            SetRagdollActive(true);

            // 발이 앞, 머리가 뒤로 가는 방향의 회전
            Vector3 backSpin = -Vector3.Cross(Vector3.up, forward) * slipBackSpin;
            Vector3 spinCenter = ragdollHips.worldCenterOfMass;
            Vector3 baseVelocity = runVelocity * slipMomentum;

            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody boneBody = ragdollBodies[i];

                // 골반보다 낮을수록 1에 가까움: 발끝 1, 허벅지 일부, 상체 0
                float legWeight = Mathf.Clamp01((hipsY - boneBody.transform.position.y) / legLength);
                Vector3 legVelocity = (forward * slipLegPull + Vector3.up * slipLegLift) * legWeight;

                Vector3 offset = boneBody.worldCenterOfMass - spinCenter;
                boneBody.linearVelocity = baseVelocity + legVelocity + Vector3.Cross(backSpin, offset);

                boneBody.maxAngularVelocity = 20f;
                boneBody.angularVelocity = backSpin;
            }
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
