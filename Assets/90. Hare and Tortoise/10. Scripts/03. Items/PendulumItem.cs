using UnityEngine;

namespace HareAndTortoise
{
    // 설치한 진자를 코스를 가로질러 흔들고, 추에 맞은 토끼·거북이를 처리한다.
    // 준비 단계와 출발 카운트다운 동안은 가운데에 멈춰 있고, "Start!"부터 흔들린다.
    // 물리 대신 시간으로 각도를 계산해서 매번 같은 폭·박자로 움직인다.
    public class PendulumItem : MonoBehaviour
    {
        [Header("Swing")]
        [SerializeField] private Transform swing;          // 돌릴 오브젝트(Swing). 로컬 Z축으로 돌면 코스를 가로지름
        [SerializeField] private float maxAngle = 26f;     // 좌우 최대 각도. 막대 6m에서 26°면 옆으로 약 2.6m(추 반지름 더해 3.1m, 다리 안쪽 3.5m)
        [SerializeField] private float swingPeriod = 2f;   // 한 번 왕복하는 시간(초)

        [Header("Hit")]
        [SerializeField] private float tortoiseSpeedMultiplier = 0.7f; // 맞은 거북이 속도 배율
        [SerializeField] private float tortoiseSlowDuration = 3f;      // 감속 시간(초). 감속 중 또 맞으면 다시 이 시간
        [SerializeField] private float tortoisePushDistance = 0.8f;    // 거북이가 추가 가던 쪽으로 밀리는 거리(m)
        [SerializeField] private float tortoisePushDuration = 0.25f;   // 밀리는 데 걸리는 시간(초)
        [SerializeField] private float hitCooldown = 1f;               // 같은 대상을 다시 맞히기까지의 시간(초)

        private bool hasStarted;
        // 흔들기 시작한 뒤 지난 시간. 음수로 시작해서 진자마다 출발 박자가 다르다.
        private float swingTime;
        private float lastHareHitTime = float.NegativeInfinity;
        private float lastTortoiseHitTime = float.NegativeInfinity;

        // 추가 지금 움직이는 수평 방향(길이 1). 멈춰 있으면 0
        private Vector3 SwingDirection
        {
            get
            {
                if (hasStarted == false || swingTime < 0f) return Vector3.zero;
                // 각도가 sin이면 각속도는 cos. 각도가 커지는 쪽이 로컬 +X(오른쪽)
                float angularSpeed = Mathf.Cos(2f * Mathf.PI * swingTime / swingPeriod);
                return angularSpeed >= 0f ? transform.right : -transform.right;
            }
        }

        private void Awake()
        {
            swingTime = -Random.Range(0f, swingPeriod);
        }

        private void Update()
        {
            if (hasStarted == false)
            {
                if (RaceManager.Instance == null || RaceManager.Instance.canStartHare == false) return;
                hasStarted = true;
            }

            // 게임 시간(deltaTime)으로 세서 일시정지 중에는 멈춘다.
            swingTime += Time.deltaTime;
            if (swingTime < 0f) return;

            float angle = maxAngle * Mathf.Sin(2f * Mathf.PI * swingTime / swingPeriod);
            swing.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // 추(PendulumBob)의 트리거에 무언가 들어왔을 때. 멈춰 있는 추는 맞히지 않는다.
        public void OnBobHit(Collider other)
        {
            Vector3 direction = SwingDirection;
            if (direction == Vector3.zero) return;

            HareController hare = other.GetComponentInParent<HareController>();
            if (hare != null)
            {
                if (Time.time - lastHareHitTime < hitCooldown) return;
                lastHareHitTime = Time.time;
                // ApplyKnockback은 넘긴 위치의 반대쪽으로 날린다. 추가 움직이는 쪽으로 날리려고 뒤쪽 점을 넘긴다.
                hare.ApplyKnockback(hare.transform.position - direction);
                return;
            }

            TortoiseController tortoise = other.GetComponentInParent<TortoiseController>();
            if (tortoise != null)
            {
                if (Time.time - lastTortoiseHitTime < hitCooldown) return;
                lastTortoiseHitTime = Time.time;
                tortoise.ApplySlow(tortoiseSpeedMultiplier, tortoiseSlowDuration);
                tortoise.ApplyPush(direction, tortoisePushDistance, tortoisePushDuration);
            }
        }
    }
}
