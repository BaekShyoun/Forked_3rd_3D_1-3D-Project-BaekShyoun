using System.Threading;
using UnityEngine;
using UnityEngine.AI;
using Cysharp.Threading.Tasks;

namespace HareAndTortoise
{
    // 토끼의 경주 이동, 수면, 피격, 래그돌 전환과 코스 복귀
    public partial class HareController : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int IsSleeping = Animator.StringToHash("IsSleeping");
        private static readonly int StandingUp = Animator.StringToHash("Base Layer.Standing Up");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");

        private CancellationToken destroyToken;

        [Header("Level Design")] 
        [SerializeField] private float moveSpeed = 3.5f;
        
        // 피격 후 복귀 설정
        [Header("Recovery Settings")]
        [SerializeField] private int returnSearchRange = 8;
        [SerializeField] private float wakeUpDuration = 10f; // 기상까지 기다리는 시간
        private Vector3 returnPos; // 수면, 피격으로 코스를 벗어난 후 돌아갈 위치
        
        public bool IsInFlight { get; private set; }
        // 공중 비행이나 기상 중에는 발소리가 나오지 않도록 실제 경로 이동만 확인한다.
        public bool IsMoving => RaceManager.Instance != null && RaceManager.Instance.canStartHare &&
            (state == HareState.ToGoal || state == HareState.ToSleep || state == HareState.Returning) &&
            agent != null && agent.enabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.01f;

        private enum HareState
        {
            ToGoal,     // 결승점 이동
            ToSleep,    // 자러가는 중
            Sleeping,   // 자는 중
            Attacked,   // 피격된 상태
            GettingUp,  // 기상 모션 중에는 이동과 추가 피격을 막는다.
            Returning,  // 복귀 중
        }
        
        // 토끼의 현재 상태
        private HareState state = HareState.ToGoal;

        // 컴포넌트
        private NavMeshAgent agent; // 경로 탐색
        private Animator animator; // 애니메이션
        private Rigidbody rootBody; // Hare Rigidbody 저장용
        private Collider rootCollider; // Hare Collider. 래그돌 사용 시 끈다.
        
        private void Awake()
        {
            destroyToken = this.GetCancellationTokenOnDestroy();
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            rootBody = GetComponent<Rigidbody>();
            rootCollider = GetComponent<Collider>();
            hasSlept = false;

            InitRagdoll();
        }
        
        private void Update()
        {
            if (RaceManager.Instance.canStartHare == false)
            {
                SetHareMoving(0f);
                return;
            }
            CheckState();
        }

        private void CheckState()
        {
            switch (state)
            {
                case HareState.ToGoal:
                    MoveToGoal();
                    break;
                case HareState.ToSleep:
                    MoveToSleep();
                    break;
                case HareState.Sleeping:
                    break;
                case HareState.Attacked:
                    break;
                case HareState.GettingUp:
                    break;
                case HareState.Returning:
                    ReturnToTrack();
                    break;
            }
        }
        
        // 애니메이션 단축 메서드
        private void SetHareMoving(float speed)
        {
            agent.speed = speed;
            animator.SetFloat(Speed, agent.speed);
        }
    }
}
