using System.Collections.Generic;
using UnityEngine;

namespace HareAndTortoise
{
    // 수상한 당근. 준비 단계에 설치하거나 경주 중에 던진다.
    // 효과가 켜진 당근은 유인 범위 안을 달리는 토끼를 불러 먹이고 재운다.
    // 던진 당근은 바닥에 닿는 순간 효과가 켜지고, 토끼에 직접 닿으면 그 자리에서 재운다.
    public class CarrotItem : MonoBehaviour
    {
        [SerializeField] private float lureRadius = 5f;  // 토끼를 부르는 범위(수평 거리)
        [SerializeField] private float eatDuration = 7f; // 먹고 잠들어 있는 시간(Stage 1 기상 대기 5초보다 조금 길게)

        // 효과가 켜진 당근 목록. 토끼가 달리면서 이 목록에서 가까운 당근을 찾는다.
        private static readonly List<CarrotItem> activeCarrots = new List<CarrotItem>();
        public static IReadOnlyList<CarrotItem> ActiveCarrots => activeCarrots;

        public float LureRadius => lureRadius;
        public float EatDuration => eatDuration;
        public bool IsActive { get; private set; }

        private Rigidbody rBody;
        private Collider[] colliders;

        private void Awake()
        {
            rBody = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>(true);
        }

        // 효과를 켠다. 설치하면 바로, 던지면 바닥에 닿을 때 부른다.
        public void Activate()
        {
            if (IsActive) return;
            IsActive = true;

            // 멈춰서 굴러가지 않게 하고, 거북이·토끼가 밟아도 막히지 않게 트리거로 바꾼다.
            // 트리거여도 준비 단계 강조·철거(OverlapSphere)에는 잡힌다.
            if (rBody != null)
            {
                if (rBody.isKinematic == false) rBody.linearVelocity = Vector3.zero;
                rBody.isKinematic = true;
            }
            foreach (Collider itemCollider in colliders)
            {
                itemCollider.enabled = true;
                itemCollider.isTrigger = true;
            }

            activeCarrots.Add(this);
        }

        // 토끼가 다 먹었을 때 부른다.
        public void Consume()
        {
            Destroy(gameObject);
        }

        // 던진 당근: 토끼에 닿으면 바로 재우고, 바닥에 닿으면 그 자리에 멈춰 효과를 켠다.
        // 나무·울타리·거북이에 닿으면 튕겨서 계속 떨어진다.
        private void OnCollisionEnter(Collision other)
        {
            if (IsActive) return;

            HareController hare = other.collider.GetComponentInParent<HareController>();
            if (hare != null)
            {
                // 받아먹은 당근은 바로 없어진다(토끼는 그 자리에서 잠듦).
                if (hare.TryEatCarrot(eatDuration))
                {
                    Consume();
                    return;
                }
                // 토끼가 이미 쓰러져 있거나 자는 중이면 그 옆에 떨어진 당근이 된다.
                Activate();
                return;
            }

            if (other.gameObject.layer != LayerMask.NameToLayer("Ground")) return;

            // 땅에 눕혀 놓는다(방향은 날아온 쪽 그대로).
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            transform.position = other.GetContact(0).point;
            Activate();
        }

        private void OnDestroy()
        {
            activeCarrots.Remove(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawWireSphere(transform.position, lureRadius);
        }
    }
}
