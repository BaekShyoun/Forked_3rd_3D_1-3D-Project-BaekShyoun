using Study.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    // 수류탄 상호작용
    public partial class TortoiseController
    {
        [Header("Grenade Settings")] 
        [SerializeField] private GameObject grenadePrefab;
        [SerializeField] private Transform grenadeHoldPoint;
        [SerializeField] private float throwSpeed = 16f;
        private GameObject heldGrenade;
        private bool isThrowing;
        private Vector3 pendingAimTarget;
        private float pendingFlightTime;
        
        # region 수류탄 로직
        
        // 수류탄 조준
        private void AimGrenade()
        {
            if (isThrowing) return;
            
            if (RaceManager.Instance.CanAttack == false) return;
            if (RaceManager.Instance.canStartTortoise == false) return;
            // 토끼를 비추는 동안에는 수류탄 꺼내기·집어넣기와 투척을 받지 않는다.
            if (IsWatchingHare) return;
            if (SimpleInput.GetMouseButton(SimpleInput.MouseButton.Right) == false) return;
            if (SimpleInput.GetKeyDown(Key.F))
            {
                if (heldGrenade == null)
                {
                    if (RaceManager.Instance.GetItemCount(ItemType.Grenade) <= 0)
                    {
                        SoundManager.Play(SoundEffect.ItemUnavailable);
                        return;
                    }
                    heldGrenade = Instantiate(grenadePrefab, grenadeHoldPoint, false);
                    SoundManager.Play(SoundEffect.GrenadeEquip);

                    heldGrenade.transform.localPosition = Vector3.zero;
                    heldGrenade.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    Destroy(heldGrenade);
                    heldGrenade = null;
                }
            }

            if (heldGrenade != null && SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Left))
            {
                // 클릭한 프레임의 방향으로 한 번 더 판정하고, 평소 미리보기는 LateUpdate에서만 계산한다.
                UpdateAimTarget();
                ThrowGrenade();
            }
        }

        private Vector3 CalculateAimVelocity()
        {
            // 카메라의 상하 각도에 약간의 투척 각도를 더하고, 던지는 힘은 일정하게 유지한다.
            float pitch = Mathf.Clamp(angleX, aimPitchMin, aimPitchMax) - throwArcAngle;
            return Quaternion.Euler(pitch, angleY, 0f) * Vector3.forward * throwSpeed;
        }
        
        // 수류탄 발사
        private void ThrowGrenade()
        {
            if (isThrowing || heldGrenade == null || isAimValid == false) return;
            if (RaceManager.Instance.TryUseItem(ItemType.Grenade) == false) return;

            // 손을 놓기 전까지 움직이므로 클릭 시점의 착지 위치와 도달 시간을 보관한다.
            pendingAimTarget = aimTarget;
            pendingFlightTime = Mathf.Max(0.05f, previewFlightTime);
            isThrowing = true;
            animator.SetTrigger(Throw);
        }
        
        public void ReleaseGrenade()
        {
            if (isThrowing == false || heldGrenade == null) return;

            GameObject grenade = heldGrenade;
            heldGrenade = null;

            grenade.transform.SetParent(null, true);

            Rigidbody rBody = grenade.GetComponent<Rigidbody>();
            rBody.isKinematic = false;

            Collider[] colliders = grenade.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = true;
            }

            // 실제 손 위치에서 출발하되, 클릭할 때 표시한 지점에 같은 시간으로 도착한다.
            Vector3 velocity = (pendingAimTarget - grenade.transform.position) / pendingFlightTime
                - Physics.gravity * (0.5f * pendingFlightTime);
            rBody.linearVelocity = velocity;
            SoundManager.Play(SoundEffect.GrenadeThrow);

            isThrowing = false;
        }
        
        # endregion
    }
}