using UnityEngine;
using UnityEngine.Serialization;

namespace Systems.FloorSystem
{
    /// <summary>
    /// Editor: [ExecuteAlways] keeps sorting live while designers place objects.
    /// Runtime: static objects sort once in OnEnable then self-disable for zero cost.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class YSort : MonoBehaviour
    {
        [Header("Sort Point")]
        [Tooltip("The reference point for sorting. Typically the feet/base of the sprite. " +
                 "Falls back to this transform if unset.")]
        [SerializeField] private Transform sortPoint;

        [Tooltip("Spawn auto-created SortPoint at the top of the sprite bounds instead of the bottom.")]
        [SerializeField] private bool spawnSortPointAtTop = false;

        // [Header("Sort Settings")]
        // [Tooltip("Multiplier for the Y position. Higher values = finer sorting granularity.")]
        private float multiplier = 1;

        [Tooltip("Added to the computed sorting order for manual fine-tuning.")]
        [SerializeField] private int offset;

        [Header("Hierarchy Sorting")]
        [Tooltip("When enabled, child SpriteRenderers receive an incremental offset " +
                 "based on their order in the hierarchy. Objects later in the hierarchy " +
                 "render in front of earlier ones.")]
        [SerializeField] private bool useHierarchySorting;

        [Tooltip("Sorting order increment per child when hierarchy sorting is active. " +
                 "Higher values create more separation between layers.")]
        [SerializeField] private int hierarchyStep = 1;

        [Header("Optimization")]
        [Tooltip("Static objects sort once at startup then disable this component at runtime.")]
        [FormerlySerializedAs("isObjectStatic")]
        [SerializeField] private bool isStatic;

        [Header("Debug")]
        [Tooltip("Draw sorting order label in the Scene view.")]
        [SerializeField] private bool showDebugLabel;

        private SpriteRenderer[] _renderers;
        private int _floorOffset;


        public Transform SortPointTransform
        {
            get => sortPoint;
            set => sortPoint = value;
        }

        public float Multiplier
        {
            get => multiplier;
            set => multiplier = value;
        }

        public int Offset
        {
            get => offset;
            set => offset = value;
        }

        public bool IsStatic
        {
            get => isStatic;
            set => isStatic = value;
        }

        public bool UseHierarchySorting
        {
            get => useHierarchySorting;
            set => useHierarchySorting = value;
        }

        public int HierarchyStep
        {
            get => hierarchyStep;
            set => hierarchyStep = value;
        }

        public int FloorOffset
        {
            get => _floorOffset;
            set => _floorOffset = value;
        }

        public bool ShowDebugLabel => showDebugLabel;

        public bool SpawnSortPointAtTop
        {
            get => spawnSortPointAtTop;
            set => spawnSortPointAtTop = value;
        }

        public SpriteRenderer[] Renderers => _renderers;
        
        public int GetCurrentSortingOrder()
        {
            Transform point = sortPoint != null ? sortPoint : transform;
            return Mathf.RoundToInt(-point.position.y * multiplier + offset)  * _floorOffset;
        }
        
        public void CollectRenderers()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>();
        }
        
        public void Sort()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                CollectRenderers();
                if (_renderers == null || _renderers.Length == 0) return;
            }

            Transform point = sortPoint != null ? sortPoint : transform;
            int baseOrder = Mathf.RoundToInt(-point.position.y * multiplier + offset)  * _floorOffset;

            bool hasNull = false;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].sortingOrder = useHierarchySorting
                        ? baseOrder + i * hierarchyStep
                        : baseOrder;
                else
                    hasNull = true;
            }

            if (hasNull)
                CollectRenderers();
        }
        
        public bool AlignSortPointToSpriteEdge()
        {
            if (sortPoint == null || sortPoint == transform) return false;

            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return false;

            float y = spawnSortPointAtTop ? sr.bounds.max.y : sr.bounds.min.y;
            sortPoint.position = new Vector3(sortPoint.position.x, y, sortPoint.position.z);
            return true;
        }

        public Transform CreateSortPointAtBase()
        {
            if (sortPoint != null && sortPoint != transform)
                return sortPoint;

            var go = new GameObject("SortPoint");
            go.transform.SetParent(transform);

            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                float y = spawnSortPointAtTop ? sr.bounds.max.y : sr.bounds.min.y;
                go.transform.position = new Vector3(transform.position.x, y, 0f);
            }
            else
            {
                go.transform.localPosition = Vector3.zero;
            }

            sortPoint = go.transform;
            return sortPoint;
        }


        private void OnEnable()
        {
            CollectRenderers();
            Sort();
        }

        private void Start()
        {
            if (Application.isPlaying && isStatic)
                enabled = false;
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Sort();
                return;
            }
#endif
            Sort();
        }

        private void OnValidate()
        {
            if (_renderers != null)
                Sort();
        }


        private void OnDrawGizmosSelected()
        {
            Transform point = sortPoint != null ? sortPoint : transform;

            Floor parentFloor = GetComponentInParent<Floor>();
            Color baseColor = parentFloor != null
                ? Floor.GetFloorColor(parentFloor.FloorIndex)
                : new Color(1f, 0.5f, 0f, 0.9f);

            Gizmos.color = baseColor;
            Gizmos.DrawWireSphere(point.position, 0.08f);
            Gizmos.DrawLine(point.position + Vector3.left * 0.12f, point.position + Vector3.right * 0.12f);

            if (sortPoint != null && sortPoint != transform)
            {
                Color lineColor = baseColor;
                lineColor.a = 0.35f;
                Gizmos.color = lineColor;
                Gizmos.DrawLine(transform.position, point.position);
            }
        }
    }
}
