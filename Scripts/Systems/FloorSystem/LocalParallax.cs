using UnityEngine;

namespace Systems.FloorSystem
{
    public class LocalParallax : MonoBehaviour
    {
        [Header("Parallax")]
        [SerializeField] private float parallaxFactor = 0.05f;
        [SerializeField] private bool affectX = true;
        [SerializeField] private bool affectY;

        private Transform _cameraTransform;
        private Vector3 _originPosition;
        private Vector3 _initialCameraPosition;
        

        private void Awake()
        {
            _originPosition = transform.position;
        }

        private void Start()
        {
            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                _cameraTransform = cam.transform;
                _initialCameraPosition = _cameraTransform.position;
            }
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

            Vector3 cameraDelta = _cameraTransform.position - _initialCameraPosition;

            float ox = affectX ? cameraDelta.x * parallaxFactor : 0f;
            float oy = affectY ? cameraDelta.y * parallaxFactor : 0f;

            transform.position = _originPosition - new Vector3(ox, oy, 0f);
        }
    }
}
