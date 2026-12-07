using UnityEngine;

namespace HareAndTortoise
{
    public class GrenadeItem : ExplosiveItem
    {
        [SerializeField] private float explosionRadius = 5f;

        private HareController FindHareInRange()
        {
            Collider[] hits
                = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider hit in hits)
            {
                HareController hare = hit.GetComponent<HareController>();
                if (hare != null) return hare;
            }
            return null;
        }
        
        private void OnCollisionEnter(Collision other)
        {
            if (CanExplode == false) return;
            bool isHitGround = (other.gameObject.layer == LayerMask.NameToLayer("Ground"));
            bool isHitHare = other.gameObject.CompareTag("Hare");
            if (isHitGround || isHitHare) Explode(FindHareInRange());
        }
    }
}