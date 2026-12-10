using UnityEngine;
using Unity.Cinemachine;

namespace HareAndTortoise
{
    // 무기 반동 로직
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class WeaponRecoil : MonoBehaviour
    {
        [SerializeField] private float cameraKick = 1.5f;
        [SerializeField] private float kickRecoverTime = 0.15f;
        private CinemachineImpulseSource impulseSource;

        public float CameraKick => cameraKick;
        public float KickRecoverTime => kickRecoverTime;

        private void Awake()
        {
            impulseSource = GetComponent<CinemachineImpulseSource>();
        }
        
        // 화면을 짧게 흔든다
        public void Shake()
        {
            impulseSource.GenerateImpulse();
        }
    }
}