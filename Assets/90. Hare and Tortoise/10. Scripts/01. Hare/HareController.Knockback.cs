using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;

namespace HareAndTortoise
{
    public partial class HareController
    {
        [Header("Knockback Settings")]
        [SerializeField] private float horizontalImpulse = 8f; // 수평 넉백
        [SerializeField] private float upwardImpulse = 5f; // 수직(위) 넉백
        [SerializeField] private float spinImpulse = 15f; // 공중제비를 위한 회전
        
        // 넉백 판정
        public void ApplyKnockback(Vector3 explosionPosition)
        {
            if (RaceManager.Instance.CanAttack == false) return;
            // 자는 중(나무 낮잠·당근)에도 맞는다. 낮잠은 Tutorial B에만 있고 거기선 공격이 꺼져 있다.
            if (state == HareState.Attacked || state == HareState.GettingUp) return;
            ReleaseCarrot();
            
            // 날아가기 직전 위치
            if (state == HareState.ToGoal)
            {
                returnPos = agent.nextPosition;
            }
            
            SetHareMoving(0f);
            state = HareState.Attacked;
            SoundManager.Play(SoundEffect.HareHit);
            
            IsInFlight = true;
            
            agent.enabled = false;
            rootBody.isKinematic = ragdollBodies.Length > 0;
            if (ragdollBodies.Length == 0)
                rootBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // 폭발 반대 방향으로 날린다
            Vector3 direction = transform.position - explosionPosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = -transform.forward;
                direction.y = 0f;
            }
            direction.Normalize();

            Vector3 impulse = direction * horizontalImpulse + Vector3.up * upwardImpulse;

            if (ragdollBodies.Length > 0)
            {
                LaunchRagdoll(impulse, direction);
                _ = RecoverFromRagdoll();
                return;
            }
            
            rootBody.AddForce(impulse, ForceMode.Impulse);
            animator.SetBool(IsSleeping, true);

            _ = RecoverFromKnockBack(rootBody);
        }
        
        public void NotifyFlightCollision(Collision collision)
        {
            if (IsInFlight == false) return;

            // 자기 몸의 다른 뼈와 부딪힌 경우는 제외한다.
            if (collision.transform.IsChildOf(transform)) return;

            Rigidbody body = ragdollHips != null ? ragdollHips : rootBody;

            // 날아오르는 순간 발이 바닥에 닿아 있어도 비행을 종료하지 않는다.
            if (body.linearVelocity.y > 0.1f && collision.contactCount > 0 &&
                collision.GetContact(0).normal.y > 0.5f) return;

            IsInFlight = false;
            // 여러 뼈가 동시에 충돌해도 첫 외부 충돌에서만 한 번 재생한다.
            SoundManager.Play(SoundEffect.HareLand);
        }

        private async UniTaskVoid RecoverFromKnockBack(Rigidbody rBody)
        {
            await UniTask.WaitForSeconds(Rule.WakeUpDuration, cancellationToken: destroyToken);
            animator.SetBool(IsSleeping, false);

            // 물리 움직임이 멈출 때까지 대기
            await UniTask.WaitUntil(() => rBody.IsSleeping(), cancellationToken: destroyToken);

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, agent.areaMask) == false)
            {
                Debug.LogWarning("토끼 주변에 복귀 가능한 NavMesh가 없습니다.");
                return;
            }

            rBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rBody.isKinematic = true;
            transform.position = hit.position;

            agent.enabled = true;
            agent.Warp(hit.position);

            TrySetReturnWaypoint(hit.position);
            SetReturnStat();
        }
    }
}