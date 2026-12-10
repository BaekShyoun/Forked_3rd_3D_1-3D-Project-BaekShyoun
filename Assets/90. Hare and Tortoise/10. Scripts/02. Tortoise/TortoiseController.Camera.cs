using UnityEngine;
using Unity.Cinemachine;

namespace HareAndTortoise
{
    // 거북이 카메라 로직
    public partial class TortoiseController
    {
        [Header("Aim Settings")]
        [SerializeField] private float aimSensitivity = 0.18f;
        [SerializeField] private float aimPitchMin = -35f;
        [SerializeField] private float aimPitchMax = 65f;
        [SerializeField] private float throwArcAngle = 10f;
        [SerializeField] private float aimCameraDistance = 2.2f;
        [SerializeField] private float aimCameraHeight = 1.4f;
        [SerializeField] private float aimShoulderOffset = 0.65f;
        [SerializeField] private float aimFieldOfView = 45f;
        [SerializeField] private float aimCameraBlendSpeed = 10f;
        [SerializeField] private float grenadePreviewRadius = 0.05f;
        private Vector3 defaultPivotLocalPosition;
        private CinemachineCamera playCamera;
        private float defaultFieldOfView;
        
        private void UpdateCameraRotation()
        {
            if (RaceManager.Instance.canStartTortoise == false) return;

            bool aiming = IsAiming || isThrowing;
            float blend = 1f - Mathf.Exp(-(aiming ? aimCameraBlendSpeed : 5f) * Time.deltaTime);
            Vector3 focus = aiming
                ? transform.position + Vector3.up * aimCameraHeight
                : transform.TransformPoint(defaultPivotLocalPosition);
            cameraPivot.position = Vector3.Lerp(cameraPivot.position, focus, blend);
            // 조준 회전은 마우스와 즉시 일치시키고 위치·확대만 부드럽게 전환한다.
            cameraPivot.rotation = Quaternion.Euler(angleX, angleY, 0f);
            distance = Mathf.Lerp(distance, aiming ? aimCameraDistance : 4f, blend);
            Vector3 cameraPosition = new Vector3(aiming ? aimShoulderOffset : 1.5f, 0f, -distance);
            Vector3 localPosition = Vector3.Lerp(cameraTransform.localPosition, cameraPosition, blend);
            Vector3 desiredPosition = cameraPivot.TransformPoint(localPosition);
            if (aiming && TryHitWorld(cameraPivot.position, desiredPosition, 0.2f, out RaycastHit cameraHit))
                desiredPosition = cameraHit.point + cameraHit.normal * 0.22f;
            cameraTransform.position = desiredPosition;

            if (playCamera != null)
            {
                LensSettings lens = playCamera.Lens;
                lens.FieldOfView = Mathf.Lerp(lens.FieldOfView,
                    aiming ? aimFieldOfView : defaultFieldOfView, blend);
                playCamera.Lens = lens;
            }
        }
    }
}