using UnityEngine;

namespace GameDevBuddies
{
    public class TerrainScanOriginPositioner : MonoBehaviour
    {
        [Header("References: ")]
        [SerializeField] private Transform _mainCameraTransform = null;
        [SerializeField] private Transform _playerTransform = null;

        private void LateUpdate()
        {
            if (_mainCameraTransform == null && Camera.main != null)
            {
                _mainCameraTransform = Camera.main.transform;
            }

            if (_playerTransform != null)
            {
                transform.position = _playerTransform.position;
            }
            else if (_mainCameraTransform != null)
            {
                transform.position = _mainCameraTransform.position;
            }

            if (_mainCameraTransform != null)
            {
                Vector3 cameraLookDirection = _mainCameraTransform.forward;
                cameraLookDirection.y = 0f;
                if (cameraLookDirection.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(cameraLookDirection.normalized, Vector3.up);
                }
            }
        }
    }
}