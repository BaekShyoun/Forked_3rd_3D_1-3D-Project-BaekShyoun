#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    // 디버그 전용: F7을 누르면 토끼에게 반드시 맞는 유탄을 한 발 쏜다. 탄약은 줄지 않는다.
    // 발사기를 들고 있으면 총구에서, 아니면 거북이 머리 위에서 쏜다.
    internal sealed class LauncherAutoAimTest : MonoBehaviour
    {
        // GrenadeShell.prefab
        private const string ShellPrefabGuid = "b7c231d8015a0bdc2821d538603103e8";
        private const float ShellSpeed = 25f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var runner = new GameObject(nameof(LauncherAutoAimTest));
            DontDestroyOnLoad(runner);
            runner.AddComponent<LauncherAutoAimTest>();
        }

        private void Update()
        {
            if (Keyboard.current == null || Keyboard.current.f7Key.wasPressedThisFrame == false) return;
            if (PauseController.IsPaused) return;
            Fire();
        }

        private static void Fire()
        {
            RaceManager race = RaceManager.Instance;
            if (race == null || race.CanAttack == false || race.canStartTortoise == false || race.IsRaceFinished)
            {
                Debug.Log("[Launcher Test] 공격 가능한 경주가 시작된 뒤에 F7을 누르세요.");
                return;
            }

            TortoiseController tortoise = FindFirstObjectByType<TortoiseController>();
            HareController hare = FindFirstObjectByType<HareController>();
            if (tortoise == null || hare == null) return;

            string path = AssetDatabase.GUIDToAssetPath(ShellPrefabGuid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning("[Launcher Test] GrenadeShell 프리팹을 불러오지 못했습니다.");
                return;
            }

            Vector3 start = FindMuzzlePosition(tortoise);
            Collider hareCollider = hare.GetComponent<Collider>();
            Vector3 target = hareCollider != null ? hareCollider.bounds.center : hare.transform.position + Vector3.up * 0.5f;

            // 거리에 맞는 비행 시간을 정하고, 그 시간에 목표에 닿는 포물선 속도를 계산한다.
            float flightTime = Mathf.Max(0.1f, Vector3.Distance(start, target) / ShellSpeed);
            Vector3 velocity = (target - start) / flightTime - Physics.gravity * (0.5f * flightTime);

            GameObject shell = Instantiate(prefab, start, Quaternion.identity);
            Collider shellCollider = shell.GetComponent<Collider>();
            foreach (Collider bodyCollider in tortoise.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(shellCollider, bodyCollider);
            shell.GetComponent<Rigidbody>().linearVelocity = velocity;

            Debug.Log($"[Launcher Test] 토끼에게 유탄 발사 (거리 {Vector3.Distance(start, target):0.0}m, 비행 {flightTime:0.00}초)");
        }

        private static Vector3 FindMuzzlePosition(TortoiseController tortoise)
        {
            foreach (Transform child in tortoise.GetComponentsInChildren<Transform>())
            {
                if (child.name == "Muzzle") return child.position;
            }
            return tortoise.transform.position + Vector3.up * 2f;
        }
    }
}
#endif
