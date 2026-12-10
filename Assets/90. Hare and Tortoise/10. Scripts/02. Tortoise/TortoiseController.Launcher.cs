using Study.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    // 거북이 유탄 발사기 로직
    public partial class TortoiseController
    {
        [Header("Grenade Launcher Settings")]
        [SerializeField] private GameObject launcherPrefab;
        [SerializeField] private GameObject shellPrefab;
        [SerializeField] private float shellSpeed = 25f;
        [SerializeField] private float fireCooldown = 0.5f;
        [SerializeField] private float wheelSwitchDelay = 0.2f;
        
        private ItemType selectedWeapon = ItemType.Grenade;
        private float nextFireTime;
        private float nextWheelTime;

        // 무기 꺼내기/넣기/바꾸기
        private void EquipWeapon(ItemType weapon)
        {
            // 이미 든 무기를 다시 고르면 넣기
            if (heldItem != null && selectedWeapon == weapon)
            {
                Destroy(heldItem);
                heldItem = null;
                return;
            }

            if (RaceManager.Instance.GetItemCount(weapon) <= 0)
            {
                SoundManager.Play(SoundEffect.ItemUnavailable);
                return;
            }

            if (heldItem != null) Destroy(heldItem);
            
            GameObject prefab = weapon == ItemType.Grenade ? grenadePrefab : launcherPrefab;
            heldItem = Instantiate(prefab, grenadeHoldPoint, false);
            heldItem.transform.localPosition = Vector3.zero;
            heldItem.transform.localRotation = Quaternion.identity;
            selectedWeapon = weapon;
            SoundManager.Play(SoundEffect.GrenadeEquip);
        }
        
        // 1·2·F·휠로 무기 고르기. 우클릭 없이 동작한다.
        private void HandleWeaponInput()
        {
            if (isThrowing) return;
            if (RaceManager.Instance.CanAttack == false) return;
            if (RaceManager.Instance.canStartTortoise == false) return;
            if (IsWatchingHare) return;

            if (SimpleInput.GetKeyDown(Key.Digit1)) EquipWeapon(ItemType.Grenade);
            else if (SimpleInput.GetKeyDown(Key.Digit2)) EquipWeapon(ItemType.GrenadeLauncher);
            else if (SimpleInput.GetKeyDown(Key.F)) EquipWeapon(selectedWeapon);
            else if (SimpleInput.GetMouseScrollDelta() != 0f && Time.time >= nextWheelTime)
            {
                // 빈손이면 마지막 무기를 꺼내고, 들고 있으면 다른 무기로 바꾼다.
                ItemType target = heldItem == null ? selectedWeapon
                    : selectedWeapon == ItemType.Grenade ? ItemType.GrenadeLauncher : ItemType.Grenade;
                EquipWeapon(target);
                nextWheelTime = Time.time + wheelSwitchDelay;
            }
        }
    }
}