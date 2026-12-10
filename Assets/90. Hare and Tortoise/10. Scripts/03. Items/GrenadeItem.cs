using UnityEngine;

namespace HareAndTortoise
{
    public class GrenadeItem : ExplosiveItem
    {
        private void OnCollisionEnter(Collision other)
        {
            if (CanExplode == false) return;
            bool isHitGround = (other.gameObject.layer == LayerMask.NameToLayer("Ground"));
            bool isHitHare = other.gameObject.CompareTag("Hare");
            if (isHitGround || isHitHare) Explode(FindHareInRange());
        }
    }
}