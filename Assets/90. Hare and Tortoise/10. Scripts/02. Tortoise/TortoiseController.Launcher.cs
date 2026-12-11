using Study.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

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
        [SerializeField] private LauncherSight launcherSight;
        
        private ItemType selectedWeapon = ItemType.Grenade;
        // 경주 중 아이템 바의 칸 순서대로 놓인 무기
        private List<ItemType> weapons;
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
            
            GameObject prefab = weapon switch
            {
                ItemType.Grenade => grenadePrefab,
                ItemType.GrenadeLauncher => launcherPrefab,
                ItemType.Carrot => carrotPrefab,
                _ => null,
            };
            if (prefab == null) return;
            heldItem = Instantiate(prefab, grenadeHoldPoint, false);
            heldItem.transform.localPosition = Vector3.zero;
            heldItem.transform.localRotation = Quaternion.identity;
            selectedWeapon = weapon;
            RaceManager.Instance.ItemUI.ShowSelectedItem(ItemPhase.Race, weapon);
            SoundManager.Play(SoundEffect.GrenadeEquip);
        }
        
        // 경주 중 아이템 바의 무기 목록을 받고, 처음에는 첫 칸 무기를 고른 상태로 둔다.
        private void SetUpWeapons()
        {
            weapons = RaceManager.Instance.GetSlotItems(ItemPhase.Race);
            if (weapons.Count > 0) selectedWeapon = weapons[0];
            RaceManager.Instance.ItemUI.ShowSelectedItem(ItemPhase.Race, selectedWeapon);
        }

        // 칸 번호 키(1~9, 0)·F·휠로 무기 고르기. 우클릭 없이 동작한다.
        private void HandleWeaponInput()
        {
            if (isThrowing) return;
            if (RaceManager.Instance.CanAttack == false) return;
            if (RaceManager.Instance.canStartTortoise == false) return;
            if (IsWatchingHare) return;
            if (weapons == null) SetUpWeapons();
            if (weapons.Count == 0) return;

            int slot = ItemSlotOrder.GetPressedSlot();
            if (slot >= 0)
            {
                // 자물쇠 칸의 키는 무시
                if (slot < weapons.Count) EquipWeapon(weapons[slot]);
            }
            else if (SimpleInput.GetKeyDown(Key.F)) EquipWeapon(selectedWeapon);
            else if (SimpleInput.GetMouseScrollDelta() != 0f && Time.time >= nextWheelTime)
            {
                // 빈손이면 마지막 무기를 꺼내고, 들고 있으면 휠 방향으로 다음 칸 무기로 바꾼다.
                ItemType target = selectedWeapon;
                if (heldItem != null)
                {
                    int step = SimpleInput.GetMouseScrollDelta() < 0f ? 1 : -1;
                    int current = Mathf.Max(0, weapons.IndexOf(selectedWeapon));
                    target = weapons[(current + step + weapons.Count) % weapons.Count];
                }
                EquipWeapon(target);
                nextWheelTime = Time.time + wheelSwitchDelay;
            }
        }
        
        // 유탄 발사 속도. 수류탄과 같은 조준 각도를 쓰고, 속도만 유탄 값으로 바꾼다.
        private Vector3 CalculateLauncherVelocity()
        {
            float pitch = Mathf.Clamp(angleX, aimPitchMin, aimPitchMax) - throwArcAngle;
            return Quaternion.Euler(pitch, angleY, 0f) * Vector3.forward * shellSpeed;
        }

        // 우클릭 조준 중 좌클릭하면 총구에서 유탄을 쏜다.
        private void FireLauncher()
        {
            if (IsAiming == false) return;
            if (selectedWeapon != ItemType.GrenadeLauncher) return;
            if (SimpleInput.GetMouseButtonDown(SimpleInput.MouseButton.Left) == false) return;
            if (Time.time < nextFireTime) return;
            if (RaceManager.Instance.TryUseItem(ItemType.GrenadeLauncher) == false) return;

            Transform muzzle = heldItem.transform.Find("Muzzle");
            GameObject shell = Instantiate(shellPrefab, muzzle.position, muzzle.rotation);

            // 쏘자마자 거북이 몸에 닿아 터지지 않게 한다.
            Collider shellCollider = shell.GetComponent<Collider>();
            foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(shellCollider, bodyCollider);

            shell.GetComponent<Rigidbody>().linearVelocity = CalculateLauncherVelocity();
            nextFireTime = Time.time + fireCooldown;
            SoundManager.Play(SoundEffect.GrenadeThrow);
            PlayRecoil(heldItem.GetComponent<WeaponRecoil>());
        }

        private void UpdateLauncherSight()
        {
            if (launcherSight == null) return;
            if (IsAiming == false || selectedWeapon != ItemType.GrenadeLauncher)
            {
                launcherSight.Hide();
                return;
            }

            Vector3 muzzle = heldItem.transform.Find("Muzzle").position;
            bool hasLanding = TraceTrajectory(muzzle,
                CalculateLauncherVelocity(), false);
            Vector3 flat = aimTarget - transform.position;
            flat.y = 0f;
            launcherSight.Show(hasLanding, aimTarget, flat.magnitude);
        }
    }
}