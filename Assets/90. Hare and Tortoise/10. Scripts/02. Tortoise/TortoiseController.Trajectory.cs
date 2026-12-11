using UnityEngine;

namespace HareAndTortoise
{
    // 투척 궤적 계산과 궤적선 및 착지 원 표시
    public partial class TortoiseController
    {
        [Header("Trajectory Settings")]
        [SerializeField] private LineRenderer trajectoryLine;
        [SerializeField] private int trajectoryPointCount = 60;
        [SerializeField] private float trajectoryTimeStep = 0.1f;
        
        [Header("Landing Circle Settings")]
        [SerializeField] private LineRenderer landingCircle;
        [SerializeField] private float landingCircleRadius = 0.5f;
        [SerializeField] private int landingCirclePointCount = 40;
        
        private readonly RaycastHit[] worldHits = new RaycastHit[32];
        
        private Vector3 aimTarget;
        private bool isAimValid;
        private float previewFlightTime;
        
        private void UpdateAimTarget()
        {
            isAimValid = false;
            if (IsAiming == false || isThrowing) return;
            isAimValid = TraceTrajectory(heldItem.transform.position, CalculateAimVelocity(), false);
        }
        
        # region 포물선 그리기
        private void DrawTrajectory()
        {
            if (RaceManager.Instance.CanAttack == false) return;
            trajectoryLine.positionCount = 0;
            landingCircle.positionCount = 0;
            // 발사기는 포물선 대신 사다리 조준선(UpdateLauncherSight)으로 보여 준다.
            if (IsAiming == false || isThrowing || IsThrowable(selectedWeapon) == false) return;
            isAimValid = TraceTrajectory(heldItem.transform.position, CalculateAimVelocity(), true);
        }

        // 미리보기와 클릭 판정에서 같은 계산을 사용하고, 첫 충돌 지점까지만 표시한다.
        private bool TraceTrajectory(Vector3 startPosition, Vector3 velocity, bool draw)
        {
            int count = Mathf.Max(2, trajectoryPointCount);
            float step = Mathf.Max(0.01f, trajectoryTimeStep);
            if (draw) trajectoryLine.positionCount = count;
            if (draw) trajectoryLine.SetPosition(0, startPosition);

            Vector3 previousPoint = startPosition;

            for (int i = 1; i < count; i++)
            {
                float time = i * step;

                Vector3 point =
                    startPosition +
                    velocity * time +
                    Physics.gravity * (0.5f * time * time);

                Vector3 segment = point - previousPoint;
                if (TryHitWorld(previousPoint, point, grenadePreviewRadius, out RaycastHit hit))
                {
                    // 충돌 순간 수류탄의 중심 위치를 보관해 발사 계산에 사용한다.
                    float fraction = segment.magnitude > 0.0001f
                        ? Mathf.Clamp01(hit.distance / segment.magnitude) : 0f;
                    aimTarget = Vector3.Lerp(previousPoint, point, fraction);
                    previewFlightTime = (i - 1 + fraction) * step;
                    if (draw)
                    {
                        trajectoryLine.SetPosition(i, aimTarget);
                        trajectoryLine.positionCount = i + 1;
                        if (hit.normal.y > 0.5f) DrawLandingCircle(hit.point, GetLandingCircleRadius());
                    }
                    return true;
                }

                if (draw) trajectoryLine.SetPosition(i, point);
                previousPoint = point;
            }
            return false;
        }

        private bool TryHitWorld(Vector3 from, Vector3 to, float radius, out RaycastHit nearest)
        {
            nearest = default;
            Vector3 segment = to - from;
            float length = segment.magnitude;
            if (length < 0.0001f) return false;
            int count = Physics.SphereCastNonAlloc(from, Mathf.Max(0.01f, radius), segment / length,
                worldHits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (worldHits[i].collider.transform.IsChildOf(transform)) continue;
                if (worldHits[i].distance >= nearestDistance) continue;
                nearest = worldHits[i];
                nearestDistance = nearest.distance;
                found = true;
            }
            return found;
        }
        
        // 수상한 당근은 착지 원을 유인 범위 크기로 그려 어디에 떨어뜨려야 토끼가 걸릴지 보여 준다.
        private float GetLandingCircleRadius()
        {
            if (selectedWeapon == ItemType.Carrot && heldItem != null &&
                heldItem.TryGetComponent(out CarrotItem carrot)) return carrot.LureRadius;
            return landingCircleRadius;
        }

        private void DrawLandingCircle(Vector3 center, float radius)
        {
            landingCircle.positionCount = landingCirclePointCount;

            for (int i = 0; i < landingCirclePointCount; i++)
            {
                float angle = i * Mathf.PI * 2f / landingCirclePointCount;

                Vector3 offset = new Vector3(
                    Mathf.Cos(angle),
                    0f,
                    Mathf.Sin(angle)) * radius;

                // 바닥과 겹쳐 깜빡이지 않도록 조금 위에 표시
                Vector3 point = center + offset + Vector3.up * 0.03f;

                landingCircle.SetPosition(i, point);
            }
        }
        # endregion
    }
}