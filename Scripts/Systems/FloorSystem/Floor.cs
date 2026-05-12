using UnityEngine;

namespace Systems.FloorSystem
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class Floor : MonoBehaviour
    {
        [Header("Floor Settings")]
        [SerializeField] private int floorIndex = 1;
        [SerializeField] private int floorSortingStep = 1;
        [SerializeField] private string displayName;
        [Tooltip("Sorting layer applied to the player's SpriteRenderers when this floor becomes active.")]
        [SerializeField] private string playerSortingLayer = "Default";

        public string PlayerSortingLayer => playerSortingLayer;

        [Header("References (optional)")]
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private Transform collidersRoot;

        [Header("Debug")]
        [SerializeField] private bool showGizmos = true;

        [SerializeField]private YSort[] _ySorts;
        [SerializeField] private Collider2D[] _colliders;

        private static readonly Color[] s_floorColors =
        {
            new Color(0.3f, 0.9f, 0.3f),
            new Color(0.3f, 0.6f, 1.0f),
            new Color(1.0f, 0.7f, 0.2f),
            new Color(0.9f, 0.3f, 0.9f),
            new Color(1.0f, 0.3f, 0.3f),
            new Color(0.3f, 0.9f, 0.9f),
        };


        public int FloorIndex
        {
            get => floorIndex;
            set
            {
                floorIndex = value;
                ApplyFloorOffset();
            }
        }

        public int FloorSortingStep
        {
            get => floorSortingStep;
            set
            {
                floorSortingStep = value;
                ApplyFloorOffset();
            }
        }

        public int ComputedFloorOffset => floorIndex * floorSortingStep;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? $"Floor {floorIndex}" : displayName;

        public Transform VisualsRoot => visualsRoot;
        public Transform CollidersRoot => collidersRoot;
        public YSort[] YSorts => _ySorts;
        public Collider2D[] Colliders => _colliders;


        public void CollectYSorts()
        {
            _ySorts = GetComponentsInChildren<YSort>(true);
        }
        

        public void CollectColliders()
        {
            Transform root = collidersRoot != null ? collidersRoot : transform;
            _colliders = root.GetComponentsInChildren<Collider2D>(true);
        }

        public void ApplyFloorOffset()
        {
            if (_ySorts == null || _ySorts.Length == 0)
            {
                CollectYSorts();
                if (_ySorts == null || _ySorts.Length == 0) return;
            }

            int floorOff = floorIndex * floorSortingStep;
            bool hasNull = false;

            for (int i = 0; i < _ySorts.Length; i++)
            {
                if (_ySorts[i] != null)
                {
                    _ySorts[i].FloorOffset = floorOff;
                    _ySorts[i].Sort();
                }
                else
                {
                    hasNull = true;
                }
            }

            if (hasNull)
                CollectYSorts();
        }

        public void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null || _colliders.Length == 0)
            {
                CollectColliders();
                if (_colliders == null || _colliders.Length == 0) return;
            }

            bool hasNull = false;

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                    _colliders[i].enabled = enabled;
                else
                    hasNull = true;
            }

            if (hasNull)
                CollectColliders();
        }

        public static Color GetFloorColor(int floorIndex)
        {
            int i = Mathf.Abs(floorIndex) % s_floorColors.Length;
            return s_floorColors[i];
        }

 


        private void OnEnable()
        {
            CollectYSorts();
            CollectColliders();
            ApplyFloorOffset();
        }

        private void Start()
        {
            ApplyFloorOffset();
        }

        private void OnValidate()
        {
            if (_ySorts != null)
                ApplyFloorOffset();
        }


        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            Color floorColor = GetFloorColor(floorIndex);

            Gizmos.color = floorColor;
            Vector3 pos = transform.position;
            Gizmos.DrawWireSphere(pos, 0.15f);

#if UNITY_EDITOR
            var style = new GUIStyle
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = floorColor }
            };
            UnityEditor.Handles.Label(pos + Vector3.up * 0.3f, $"Floor {floorIndex}", style);
#endif
        }
    }
}
