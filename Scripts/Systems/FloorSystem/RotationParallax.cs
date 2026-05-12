using UnityEngine;

namespace Systems.FloorSystem
{
    public class RotationParallax : MonoBehaviour
    {
        [Header("Rotation Parallax")]
        [SerializeField] private float rotationFactor = 5f;

        [Header("Clamp")]
        [SerializeField] private float minXRotation = -15f;
        [SerializeField] private float maxXRotation = 15f;

        private Transform _cameraTransform;
        private Vector3 _initialCameraPosition;
        private Quaternion _originRotation;
        private Floor _floor;
        private FloorParallax _floorParallax;

        private void Awake()
        {
            _originRotation = transform.localRotation;
            _floor = GetComponentInParent<Floor>();
            _floorParallax = GetComponentInParent<FloorParallax>();
        }

        private void OnEnable()
        {
            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                _cameraTransform = cam.transform;
                _initialCameraPosition = _cameraTransform.position;
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;

            float cameraDeltaY = _cameraTransform.position.y - _initialCameraPosition.y;

            float angle = -cameraDeltaY * rotationFactor;

            if (_floor != null && _floorParallax != null)
            {
                int distance = Mathf.Abs(_floor.FloorIndex - FloorParallax.CurrentFloorIndex);
                float scale = _floorParallax.ComputeScaleForDistance(distance);
                angle *= scale;
            }

            angle = Mathf.Clamp(angle, minXRotation, maxXRotation);
            transform.localRotation = _originRotation * Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
