using UnityEngine;
using Unity.Cinemachine;

namespace HareAndTortoise
{
    public abstract class ExplosiveItem : MonoBehaviour
    {
        [SerializeField] private GameObject explosionEffectPrefab;
        [SerializeField] private float explosionEffectLifetime = 5f;
        [SerializeField] private AudioClip explosionSound;
        [SerializeField, Range(0f, 1f)] private float explosionVolume = 1f;
        [SerializeField] private float explosionRadius = 5f;

        private bool hasExploded;
        private CinemachineImpulseSource impulseSource;

        protected virtual void Awake()
        {
            impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        // 아직 안터짐 + 공격 가능함 상태일 때 터질 수 있다.
        protected bool CanExplode
            => hasExploded == false && RaceManager.Instance.CanAttack;
        
        // 터지는 시점은 각 아이템이 정하고, 터진 뒤의 처리는 공통으로 처리
        protected void Explode(HareController hare)
        {
            if (CanExplode == false) return;
            hasExploded = true;
            if (hare != null)
                hare.ApplyKnockback(transform.position);

            if (explosionEffectPrefab != null)
            {
                GameObject effect
                    = Instantiate(explosionEffectPrefab, transform.position,
                        Quaternion.identity);
                Destroy(effect, explosionEffectLifetime);
            }

            if (explosionSound != null)
                    AudioSource.PlayClipAtPoint(explosionSound,
                        transform.position, explosionVolume);
                
            impulseSource.GenerateImpulse(
                    new Vector3(Random.value < 0.5f? -1:1, 1, 0));
            Destroy(gameObject);
        }
        
        // 폭발 범위 안에 있는 토끼를 찾는다. 없으면 null
        protected HareController FindHareInRange()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider hit in hits)
            {
                HareController hare = hit.GetComponent<HareController>();
                if (hare != null) return hare;
            }

            return null;
        }
    }
}