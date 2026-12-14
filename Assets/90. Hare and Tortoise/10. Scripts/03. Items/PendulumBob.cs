using UnityEngine;

namespace HareAndTortoise
{
    // 진자 추(Bob)에 붙는다. 추의 트리거에 들어온 것을 부모 진자(PendulumItem)에게 넘긴다.
    // 루트의 철거 선택용 트리거와 섞이지 않도록 추에서만 받는다.
    public class PendulumBob : MonoBehaviour
    {
        private PendulumItem pendulum;

        private void Awake()
        {
            pendulum = GetComponentInParent<PendulumItem>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (pendulum != null) pendulum.OnBobHit(other);
        }
    }
}
