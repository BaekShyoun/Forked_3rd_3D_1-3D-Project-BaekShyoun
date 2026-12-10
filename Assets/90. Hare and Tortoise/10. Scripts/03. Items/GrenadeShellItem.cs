using UnityEngine;

namespace HareAndTortoise
{
    public class GrenadeShellItem : ExplosiveItem
    {
        // 아무것도 못 맞혔을 때 삭제될 때까지 걸리는 시간
        [SerializeField] private float lifetime = 5f;

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }
        
        // 콜라이더가 있는 것이면 무엇에 닿든 터진다.
        private void OnCollisionEnter(Collision other)
        {
            if (CanExplode == false) return;
            Explode(FindHareInRange());
        }
    }
}