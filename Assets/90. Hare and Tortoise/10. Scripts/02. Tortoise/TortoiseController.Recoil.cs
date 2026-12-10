using UnityEngine;

namespace HareAndTortoise
{
    // 무기 반동
    public partial class TortoiseController
    {
        private float recoilPitch;
        private float recoilRecoverSpeed;
        
        // 반동이 있는 무기를 쏜 직후 호출
        private void PlayRecoil(WeaponRecoil recoil)
        {
            if (recoil == null) return;
            recoil.Shake();

            float kick = Mathf.Min(recoil.CameraKick,
                Mathf.Max(0f, angleX - aimPitchMin));
            angleX -= kick;
            recoilPitch += kick;
            recoilRecoverSpeed = recoilPitch / Mathf.Max(0.01f, recoil.KickRecoverTime);
        }

        private void RecoverRecoil()
        {
            if (recoilPitch <= 0f) return;
            float step = Mathf.Min(recoilPitch, recoilRecoverSpeed * Time.deltaTime);
            angleX += step;
            recoilPitch -= step;
        }
    }
}