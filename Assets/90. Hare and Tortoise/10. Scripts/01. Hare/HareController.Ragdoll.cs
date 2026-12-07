using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;

namespace HareAndTortoise
{
    // 래그돌 관련 로직
    public partial class HareController
    {
        [Header("Ragdoll Settings")]
        [SerializeField] private Rigidbody ragdollHips; // 골반 Rigidbody
        public Transform FlightCameraTarget => ragdollHips != null ? ragdollHips.transform : transform;
        
        private Rigidbody[] ragdollBodies; // 골반의 자식객체에 있는 Rigidbody
        private Vector3[] ragdollLocalPositions; // 각 뼈의 위치
        private Quaternion[] ragdollLocalRotations; // 각 뼈의 회전
        
        private void InitRagdoll()
        {
            ragdollBodies = ragdollHips != null 
                ? ragdollHips.GetComponentsInChildren<Rigidbody>(true) : new Rigidbody[0];
            ragdollLocalPositions = new Vector3[ragdollBodies.Length];
            ragdollLocalRotations = new Quaternion[ragdollBodies.Length];

            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Transform bone = ragdollBodies[i].transform;

                ragdollLocalPositions[i] = bone.localPosition;
                ragdollLocalRotations[i] = bone.localRotation;
                
                if (bone.GetComponent<HareFlightCollision>() == null)
                {
                    bone.gameObject.AddComponent<HareFlightCollision>();
                }

            }
            
            if (ragdollBodies.Length == 0 && GetComponent<HareFlightCollision>() == null)
            {
                gameObject.AddComponent<HareFlightCollision>();
            }
            
            SetRagdollActive(false);
        }

        private void LaunchRagdoll(Vector3 impulse, Vector3 direction)
        {
            SetRagdollActive(true);

            Vector3 spinAxis = Vector3.Cross(Vector3.up, direction);

            Vector3 spinVelocity = spinAxis * spinImpulse;
            Vector3 spinCenter = ragdollHips.worldCenterOfMass;
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody boneBody = ragdollBodies[i];

                Vector3 offset = boneBody.worldCenterOfMass - spinCenter;

                boneBody.linearVelocity = impulse + Vector3.Cross(spinVelocity, offset);

                boneBody.maxAngularVelocity = 20f;
                boneBody.angularVelocity = spinVelocity;
            }
        }
        
        private void SetRagdollActive(bool isActive)
        {
            if (ragdollBodies.Length == 0) return;
            
            animator.enabled = isActive == false;
            if (rootCollider != null)
            {
                rootCollider.enabled = isActive == false;
            }

            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rBody = ragdollBodies[i];

                // 빠르게 날아갈 때는 연속 충돌 검출, 비활성 상태에서는 일반 검출을 사용한다.
                if (isActive == false)
                    rBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
                rBody.isKinematic = isActive == false;
                if (isActive)
                    rBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rBody.detectCollisions = isActive;
            }
        }

        private void ResetRagdollPose()
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Transform bone = ragdollBodies[i].transform;

                bone.localPosition = ragdollLocalPositions[i];
                bone.localRotation = ragdollLocalRotations[i];
            }
        }

        private bool IsRagdollSleeping()
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                if (ragdollBodies[i].IsSleeping() == false) return false;
            }

            return true;
        }

        private async UniTaskVoid RecoverFromRagdoll()
        {
            await UniTask.WaitForSeconds(Rule.WakeUpDuration, cancellationToken: destroyToken);
            float time = 0f;
            while (IsRagdollSleeping() == false && time < 3f)
            {
                await UniTask.NextFrame(cancellationToken: destroyToken);
                time += Time.deltaTime;
            }

            Vector3 recoveryPosition = ragdollHips.position;
            bool foundPosition 
                = NavMesh.SamplePosition(recoveryPosition, out NavMeshHit hit, 3f, agent.areaMask);

            // 수관 위라서 지면을 찾지 못하면, 나무를 관통해 옮기지 않고 물리 상태로 빠져나온다.
            if (IsSupportedByTree())
            {
                await SlideOffTree();
                recoveryPosition = ragdollHips.position;
                foundPosition = NavMesh.SamplePosition(recoveryPosition, out hit, 3f, agent.areaMask);
            }

            // 최종 착지 위치에서 가까운 경유 지점을 복귀 목표 지점으로 정한다.
            TrySetReturnWaypoint(recoveryPosition);

            if (foundPosition == false) 
            { 
                foundPosition = NavMesh.SamplePosition(returnPos, out hit, 3f, agent.areaMask);
            }
            
            // 탐색을 실패했을 때의 임시 방편임. 나중에 수정될 것.
            if (foundPosition == false)
            {
                Debug.LogWarning("토끼가 복귀할 NavMesh를 찾지 못했습니다.");
                return;
            }
            
            state = HareState.GettingUp;
            IsInFlight = false;
            SetRagdollActive(false);
            ResetRagdollPose();

            transform.position = hit.position;
            animator.SetBool(IsSleeping, false);
            animator.SetFloat(Speed, 0f);

            // NavMeshAgent를 끈 상태에서 클립을 끝까지 재생한다.
            animator.Play(StandingUp, 0, 0f);
            animator.Update(0f);
            SoundManager.Play(SoundEffect.HareGetUp);
            while (animator.GetCurrentAnimatorStateInfo(0).fullPathHash == StandingUp &&
                   animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                await UniTask.NextFrame(cancellationToken: destroyToken);
            }

            animator.Play(Idle, 0, 0f);
            agent.enabled = true;
            if (agent.Warp(hit.position) == false) return;
            agent.ResetPath();
            SetReturnStat();
        }

        private bool IsSupportedByTree()
        {
            RaycastHit[] hits = Physics.RaycastAll(ragdollHips.position + Vector3.up * 0.3f,
                Vector3.down, 3f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.gameObject.name == "Tree Collision") return true;
            }
            return false;
        }

        private async UniTask SlideOffTree()
        {
            float elapsed = 0f;
            while (elapsed < 6f && IsSupportedByTree())
            {
                Vector3 direction = returnPos - ragdollHips.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f) direction = -transform.forward;
                direction.Normalize();
                for (int i = 0; i < ragdollBodies.Length; i++)
                {
                    Rigidbody body = ragdollBodies[i];
                    Vector3 velocity = body.linearVelocity;
                    velocity.x = direction.x * 2.5f;
                    velocity.z = direction.z * 2.5f;
                    body.linearVelocity = velocity;
                    body.WakeUp();
                }
                await UniTask.WaitForFixedUpdate(cancellationToken: destroyToken);
                elapsed += Time.fixedDeltaTime;
            }

            // 수관을 벗어난 뒤에도 낙하와 착지는 물리로 처리한다.
            elapsed = 0f;
            while (IsRagdollSleeping() == false && elapsed < 3f)
            {
                await UniTask.WaitForFixedUpdate(cancellationToken: destroyToken);
                elapsed += Time.fixedDeltaTime;
            }
        }
    }
}