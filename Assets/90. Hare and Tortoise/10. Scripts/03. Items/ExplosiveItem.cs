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
    }
}