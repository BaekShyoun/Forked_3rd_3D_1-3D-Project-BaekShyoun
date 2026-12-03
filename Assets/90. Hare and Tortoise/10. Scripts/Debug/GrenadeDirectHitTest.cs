#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    internal sealed class GrenadeDirectHitTest : MonoBehaviour
    {
        // TortoiseGrenade.prefab
        private const string GrenadePrefabGuid = "7ec14736583e52e4f8ff00b8b2cd9741";
        private const float LaunchClearance = 0.35f;
        private const float LaunchSpeed = 30f;
        private static readonly Vector3[] LimbApproaches =
        {
            Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back
        };

        private Collider expectedTarget;
        private bool isProjectileProbe;
        private bool hasLoggedCollision;
        private Coroutine limbTest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var runner = new GameObject(nameof(GrenadeDirectHitTest));
            DontDestroyOnLoad(runner);
            runner.AddComponent<GrenadeDirectHitTest>();
        }

        private void Update()
        {
            if (isProjectileProbe || Keyboard.current == null) return;

            if (limbTest != null) return;

            if (Keyboard.current.f9Key.wasPressedThisFrame)
            {
                HareController hare = FindFirstObjectByType<HareController>();
                if (hare != null && CanLaunch())
                    limbTest = StartCoroutine(LaunchAtLimbWhenReady(hare));
            }
            else if (Keyboard.current.f8Key.wasPressedThisFrame)
                LaunchAtHare(aimAtLimb: false);
        }

        private IEnumerator LaunchAtLimbWhenReady(HareController hare)
        {
            // Let StartCoroutine assign its handle before the routine can finish.
            yield return null;

            if (hare != null && !hare.IsInFlight)
                LaunchAtHare(aimAtLimb: false);

            float deadline = Time.unscaledTime + 1f;
            while (hare != null && !hare.IsInFlight && Time.unscaledTime < deadline)
                yield return null;

            if (hare != null && hare.IsInFlight)
            {
                // Allow the ragdoll colliders to enter the physics scene.
                yield return new WaitForFixedUpdate();
                LaunchAtHare(aimAtLimb: true);
            }
            else
            {
                Debug.LogWarning("[Grenade Test] The setup shot did not activate the ragdoll. Check its first-hit log.");
            }

            limbTest = null;
        }

        private static bool CanLaunch()
        {
            RaceManager race = RaceManager.Instance;
            if (race != null && race.CanAttack && race.canStartTortoise && !race.IsRaceFinished)
                return true;

            Debug.Log("[Grenade Test] Start an active race with grenades enabled, then press F8 or F9.");
            return false;
        }

        private static void LaunchAtHare(bool aimAtLimb)
        {
            if (!CanLaunch()) return;

            HareController hare = FindFirstObjectByType<HareController>();
            if (hare == null) return;

            Collider target = hare.GetComponent<Collider>();
            Vector3 approach = hare.transform.forward;
            Vector3 launchPoint;

            if (aimAtLimb)
            {
                if (!TryFindLimb(hare, out target, out approach, out launchPoint))
                {
                    Debug.LogWarning("[Grenade Test] Ragdoll active, but no exposed arm or leg collider was found.");
                    return;
                }
            }
            else if (target == null || !target.enabled || target.isTrigger || !target.CompareTag("Hare") ||
                     !TryGetLaunchPoint(target, approach, out launchPoint))
            {
                Debug.LogWarning("[Grenade Test] No reachable Hare-tagged body collider. Try again after the hare recovers.");
                return;
            }

            string prefabPath = AssetDatabase.GUIDToAssetPath(GrenadePrefabGuid);
            TortoiseGrenade prefab = AssetDatabase.LoadAssetAtPath<TortoiseGrenade>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Grenade Test] TortoiseGrenade prefab could not be loaded.");
                return;
            }

            TortoiseGrenade grenade = Instantiate(prefab, launchPoint, Quaternion.identity);
            GrenadeDirectHitTest probe = grenade.gameObject.AddComponent<GrenadeDirectHitTest>();
            probe.isProjectileProbe = true;
            probe.expectedTarget = target;
            Rigidbody body = grenade.GetComponent<Rigidbody>();
            foreach (Collider grenadeCollider in grenade.GetComponentsInChildren<Collider>())
                grenadeCollider.enabled = true;

            body.isKinematic = false;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 targetVelocity = target.attachedRigidbody != null ? target.attachedRigidbody.linearVelocity : Vector3.zero;
            body.linearVelocity = targetVelocity - approach * LaunchSpeed;

            // Clean up a missed test projectile without leaving it in the scene.
            Destroy(grenade.gameObject, 2f);
        }

        private static bool TryFindLimb(HareController hare, out Collider target,
            out Vector3 approach, out Vector3 launchPoint)
        {
            foreach (Collider candidate in hare.GetComponentsInChildren<Collider>())
            {
                Rigidbody body = candidate.attachedRigidbody;

                if (!candidate.enabled || candidate.isTrigger || body == null || !body.detectCollisions ||
                    !IsLimb(candidate))
                    continue;

                foreach (Vector3 direction in LimbApproaches)
                {
                    if (!TryGetLaunchPoint(candidate, direction, out launchPoint)) continue;
                    target = candidate;
                    approach = direction;
                    return true;
                }
            }

            target = null;
            approach = default;
            launchPoint = default;
            return false;
        }

        private static bool IsLimb(Collider collider) =>
            collider.name.Contains("Arm") || collider.name.Contains("Leg");

        private static bool TryGetLaunchPoint(Collider target, Vector3 approach, out Vector3 launchPoint)
        {
            Bounds bounds = target.bounds;
            float rayLength = bounds.extents.magnitude + 1f;
            Vector3 origin = bounds.center + approach * rayLength;
            if (target.Raycast(new Ray(origin, -approach), out RaycastHit hit, rayLength + 0.1f))
            {
                launchPoint = hit.point + approach * LaunchClearance;
                if (Physics.Raycast(launchPoint, -approach, out RaycastHit firstHit,
                        LaunchClearance + 0.02f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    return firstHit.collider == target;
            }

            launchPoint = default;
            return false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isProjectileProbe || hasLoggedCollision) return;

            hasLoggedCollision = true;
            Collider actual = collision.collider;
            bool isExpectedHit = actual == expectedTarget;
            bool hitLimb = IsLimb(actual) && actual.GetComponentInParent<HareController>() != null;
            bool hasHareTag = collision.gameObject.CompareTag("Hare");
            bool isGround = collision.gameObject.layer == LayerMask.NameToLayer("Ground");
            Debug.Log($"[Grenade Test] First hit: {actual.name}, expected collider: {isExpectedHit}, hare limb: {hitLimb}, " +
                      $"collision tag: {collision.gameObject.tag}, matches explosion rule: {hasHareTag || isGround}.");
        }
    }
}
#endif
