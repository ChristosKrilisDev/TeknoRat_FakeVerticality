using UnityEngine;

namespace Systems.FloorSystem
{

    [RequireComponent(typeof(Floor))]
    public class FloorParallax : MonoBehaviour
    {
        [SerializeField] private Transform origin;
        
        [Header("Parallax")]
        [SerializeField] private float parallaxFactor = 0.05f;
        [SerializeField] private bool affectX = true;
        [SerializeField] private bool affectY;

        [Header("Scale")]
        [SerializeField] private bool useScaling;
        [SerializeField] private float parallaxScaleFactor = 0.05f;

        [Header("Floor Transition")]
        [SerializeField] private float transitionSpeed = 8f;

        private static int s_currentFloorIndex = 1;
        private static Vector3 s_initialCameraPosition;
        private static bool s_initialCameraPositionSet;

        private Floor _floor;
        private Transform _cameraTransform;
        private Vector3 _originPosition;
        private int _lastCurrentFloorIndex;
        private Vector3 _transitionOffset;
        private Vector3 _originScale;
        private float _scaleTransitionCurrent;


        public static int CurrentFloorIndex
        {
            get => s_currentFloorIndex;
            set => s_currentFloorIndex = value;
        }

        public float ParallaxFactor
        {
            get => parallaxFactor;
            set => parallaxFactor = value;
        }

        public bool AffectX
        {
            get => affectX;
            set => affectX = value;
        }

        public bool AffectY
        {
            get => affectY;
            set => affectY = value;
        }


        public void SnapToTarget()
        {
            _transitionOffset = Vector3.zero;
            origin.position = ComputeTarget(s_currentFloorIndex);

            if (useScaling)
            {
                _scaleTransitionCurrent = ComputeTargetScale(s_currentFloorIndex);
                transform.localScale = _originScale * _scaleTransitionCurrent;
            }
        }

        public void ResetPosition()
        {
            origin.position = _originPosition;
            transform.localScale = _originScale;
            _transitionOffset = Vector3.zero;
            _scaleTransitionCurrent = 1f;
            if (_cameraTransform != null)
            {
                s_initialCameraPosition = _cameraTransform.position;
                s_initialCameraPositionSet = true;
            }
        }

        /// <summary>
        /// Returns where a child Transform would be if this floor were at its original
        /// (unscaled) state. Use this to read correct positions from a scaled floor.
        /// </summary>
        public Vector3 GetPositionAtOriginalScale(Transform child)
        {
            if (!useScaling || child == null) return child != null ? child.position : Vector3.zero;

            Vector3 savedScale = transform.localScale;
            Vector3 savedOriginPos = origin.position;

            transform.localScale = _originScale;
            origin.position = _originPosition;

            Vector3 result = child.position;

            transform.localScale = savedScale;
            origin.position = savedOriginPos;

            return result;
        }


        private void Awake()
        {
            _floor = GetComponent<Floor>();
            _originScale = transform.localScale;
            _originPosition = origin.position;
        }

        private void OnEnable()
        {
            _lastCurrentFloorIndex = s_currentFloorIndex;
            _transitionOffset = Vector3.zero;
            _scaleTransitionCurrent = ComputeTargetScale(s_currentFloorIndex);

            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                _cameraTransform = cam.transform;
                if (!s_initialCameraPositionSet)
                {
                    s_initialCameraPosition = _cameraTransform.position;
                    s_initialCameraPositionSet = true;
                }
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null || _floor == null) return;

            int currentFloor = s_currentFloorIndex;
            
            if (currentFloor != _lastCurrentFloorIndex)
            {
                Vector3 newTarget = ComputeTarget(currentFloor);
                _transitionOffset = transform.position - newTarget;
                _lastCurrentFloorIndex = currentFloor;
            }
            
            if (_transitionOffset.sqrMagnitude > 0.0001f)
            {
                _transitionOffset = Vector3.Lerp(_transitionOffset, Vector3.zero, Time.deltaTime * transitionSpeed);
            }
            else
            {
                _transitionOffset = Vector3.zero;
            }

            origin.position = ComputeTarget(currentFloor) + _transitionOffset;

            if (useScaling)
            {
                float targetScale = ComputeTargetScale(currentFloor);
                _scaleTransitionCurrent = Mathf.Lerp(
                    _scaleTransitionCurrent, targetScale,
                    Time.deltaTime * transitionSpeed);
                transform.localScale = _originScale * _scaleTransitionCurrent;
            }
        }

        public float ComputeScaleForDistance(int distance)
        {
            if (distance == 0) return 1f;
            return Mathf.Max(0.01f, 1f - parallaxScaleFactor * Mathf.Abs(distance));
        }

        private float ComputeTargetScale(int currentFloor)
        {
            int distance = _floor.FloorIndex - currentFloor;
            return ComputeScaleForDistance(distance);
        }

        private Vector3 ComputeTarget(int currentFloor)
        {
            int distance = _floor.FloorIndex - currentFloor;

            if (distance == 0)
                return _originPosition;

            Vector3 cameraDelta = _cameraTransform.position - s_initialCameraPosition;
            float factor = parallaxFactor * distance;

            float ox = affectX ? cameraDelta.x * factor : 0f;
            float oy = affectY ? cameraDelta.y * factor : 0f;

            return _originPosition - new Vector3(ox, oy, 0f);
        }


        [ContextMenu("Reset Position")]
        private void MoveLevelHelper()
        {
            origin.position = ComputeTarget(s_currentFloorIndex) + _transitionOffset;
        }
    }
}
