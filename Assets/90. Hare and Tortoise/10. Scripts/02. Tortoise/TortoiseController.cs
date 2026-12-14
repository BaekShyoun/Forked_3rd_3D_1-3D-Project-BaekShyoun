using Study.Utilities;
using UnityEngine;
using Unity.Cinemachine;
using Cursor = UnityEngine.Cursor;

namespace HareAndTortoise
{
    public partial class TortoiseController : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Throw = Animator.StringToHash("Throw");
        private static readonly int Aiming = Animator.StringToHash("IsAiming");

        [Header("Move Settings")]   
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float horizontalSensitivity = 1.0f;
        [SerializeField] private float verticalSensitivity = 1.0f;
        [SerializeField] private float lockOnSensitivity = 0.1f;
        
        [SerializeField] private float pitchAngleMin;
        [SerializeField] private float pitchAngleMax;

        public bool IsMoving { get; private set; }

        public bool IsAiming => 
            RaceManager.Instance.CanAttack && RaceManager.Instance.canStartTortoise && heldItem != null
            && SimpleInput.GetMouseButton(SimpleInput.MouseButton.Right) && IsWatchingHare == false;

        // 토끼 비행 카메라가 화면을 차지하는 동안(전환 블렌드 포함)에는 거북이 조작을 멈춘다.
        private bool IsWatchingHare => hareFlightCamera != null && hareFlightCamera.IsShowingHare;
        
        [Header("Ref")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float distance = 4f; // radius. 공전 궤도의 크기
        
        // 입력 회전량들을 모아둘겁니다
        private float angleX = 0.0f;
        private float angleY = 0.0f;
        
        // 자식 객체 animator
        private Animator animator;
        private HareFlightCameraController hareFlightCamera;

        private void Awake()
        {
            defaultPivotLocalPosition = cameraPivot.localPosition;
            playCamera = cameraTransform.GetComponent<CinemachineCamera>();
            if (playCamera != null) defaultFieldOfView = playCamera.Lens.FieldOfView;
            animator = GetComponentInChildren<Animator>();
            hareFlightCamera = FindFirstObjectByType<HareFlightCameraController>();
        }

        private void Update()
        {
            if (PauseController.IsPaused) return;
            LockCursor();
            UpdatePosition();
            UpdatePush();
            ResolveObstacles();
            UpdateAngle();
            RecoverRecoil();

            // 조준 중에는 이동 방향과 관계없이 상체가 겨누는 방향을 향한다.
            if (IsAiming || isThrowing) transform.rotation = Quaternion.Euler(0f, angleY, 0f);

            // 무기 고르기
            HandleWeaponInput();
            
            // 조준 및 발사
            AimGrenade();
            FireLauncher();

            // 공격 가능한 씬에서만 조준 상태에 맞춰 상체 준비 자세를 유지한다.
            if (RaceManager.Instance.CanAttack)
                animator.SetBool(Aiming, IsAiming && isThrowing == false);

            if (HasRoute && RaceManager.Instance.canStartTortoise)
                CheckStageRoute();
        }

        private void LateUpdate()
        {
            UpdateCameraRotation();
            DrawTrajectory();
            UpdateLauncherSight();
        }

        private void UpdateAngle()
        {
            if (RaceManager.Instance.canStartTortoise == false) return;
            if (isThrowing) return;
            // 토끼를 비추는 동안 화면 밖에서 시점이 돌아가지 않도록 막는다.
            if (IsWatchingHare) return;
            Vector2 delta = SimpleInput.GetMouseDelta() * GameSettings.MouseSensitivity;
            if (IsAiming)
            {
                angleX = Mathf.Clamp(angleX - delta.y * aimSensitivity, aimPitchMin, aimPitchMax);
                angleY += delta.x * aimSensitivity;
                return;
            }
            // 우클릭 시(락온 시) 감도 떨구기
            angleX -= SimpleInput.GetMouseButton(SimpleInput.MouseButton.Right)
                ? (delta.y * verticalSensitivity) * lockOnSensitivity : (delta.y * verticalSensitivity);
            angleY += SimpleInput.GetMouseButton(SimpleInput.MouseButton.Right)
                ? (delta.x * horizontalSensitivity) * lockOnSensitivity : (delta.x * horizontalSensitivity);
            angleX = Mathf.Clamp(angleX, pitchAngleMin, pitchAngleMax);
        }
        
        private void UpdatePosition()
        {
            IsMoving = false;
            animator.SetFloat(Speed, 0f);
            if (RaceManager.Instance.canStartTortoise == false) return;
            // 토끼를 비추는 동안 화면 밖에서 거북이가 이동하지 않도록 막는다.
            if (IsWatchingHare) return;
            Vector2 inputAxis = SimpleInput.GetMoveAxisRaw();
            if (inputAxis.sqrMagnitude < 0.00001f) return;

            float speed = CurrentMoveSpeed;
            animator.SetFloat(Speed, speed);
            // inputAxis를 3차원 입력 벡터로 바꿔줍니다.
            Vector3 inputVector = new Vector3(inputAxis.x, 0f, inputAxis.y);
            
            // angleY의 값을 기준으로 회전량을 생성해 줍니다.
            // pivot의 로컬 기준이 됩니다. 카메라의 좌우 각도가 담겨있음
            Quaternion yaw = Quaternion.Euler(0f, angleY, 0f);
            
            // inputVector를 yaw만큼 회전시킨 이동 벡터를 생성합니다.            
            Vector3 moveVector = (yaw * inputVector).normalized;
            // 내가 이번 프레임에 이동해야할 월드 벡터가 나옵니다.
            transform.position += moveVector * (speed * Time.deltaTime);
            IsMoving = speed > 0f;

            // 몸과 루트의 회전적용합니다
            Quaternion targetRotation = Quaternion.LookRotation(moveVector);
            transform.rotation = targetRotation;
        }
        
        private void LockCursor()
        {
            bool showCursor = RaceManager.Instance.IsPreParing ||
                              RaceManager.Instance.IsRaceFinished;

            Cursor.visible = showCursor;
            Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }
}

