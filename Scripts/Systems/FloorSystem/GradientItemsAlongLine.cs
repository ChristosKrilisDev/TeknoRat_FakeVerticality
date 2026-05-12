using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class GradientItemsAlongLine : MonoBehaviour
{
    [Header("Anchors")]
    [SerializeField] private Transform _bottomAnchor;
    [SerializeField] private Transform _topAnchor;

    [Header("Prefab")]
    [SerializeField] private GameObject _itemPrefab;

    [Header("Placement")]
    [Min(1)]
    [SerializeField] private int _itemCount = 5;

    [SerializeField] private bool _includeEndpoints = true;
    [SerializeField] private Vector3 _positionOffset = Vector3.zero;

    [Header("Scale Gradient")]
    [SerializeField] private float _bottomScale = 0.75f;
    [SerializeField] private float _topScale = 1f;

    [Header("Rotation")]
    [SerializeField] private bool _alignToLine = true;
    [SerializeField] private float _rotationOffsetDegrees = 0f;

    [Header("Runtime")]
    [SerializeField] private bool _rebuildContinuously = true;

    [Header("Generated Children")]
    [SerializeField] private string _generatedPrefix = "Generated_";

    private readonly List<Transform> _instances = new();

    private void OnEnable()
    {
        if (_rebuildContinuously)
            Rebuild();
    }

    private void LateUpdate()
    {
        if (_rebuildContinuously)
            Rebuild();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!gameObject.scene.IsValid())
            return;

        if (_itemCount < 1)
            _itemCount = 1;

        if (_rebuildContinuously)
            Rebuild();
    }
#endif

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        if (_bottomAnchor == null || _topAnchor == null || _itemPrefab == null)
        {
            Debug.LogWarning($"[{nameof(GradientItemsAlongLine)}] Missing anchors or prefab.", this);
            return;
        }

        if (_itemCount < 1)
            _itemCount = 1;

        ClearGeneratedChildren();
        CreateAndPlaceChildren();
    }

    [ContextMenu("Clear Generated Children")]
    public void ClearGeneratedChildren()
    {
        _instances.Clear();

        List<GameObject> toDelete = new List<GameObject>();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child == null)
                continue;

            if (child.name.StartsWith(_generatedPrefix))
                toDelete.Add(child.gameObject);
        }

        for (int i = 0; i < toDelete.Count; i++)
        {
            DestroyObject(toDelete[i]);
        }
    }

    private void CreateAndPlaceChildren()
    {
        Vector3 start = _bottomAnchor.position;
        Vector3 end = _topAnchor.position;
        Vector3 direction = end - start;

        if (direction.sqrMagnitude < 0.000001f)
        {
            Debug.LogWarning($"[{nameof(GradientItemsAlongLine)}] Bottom and top anchors are too close.", this);
            return;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + _rotationOffsetDegrees;

        for (int i = 0; i < _itemCount; i++)
        {
            Transform item = CreateInstance(i);
            _instances.Add(item);

            float t;
            if (_itemCount == 1)
            {
                t = 0f;
            }
            else if (_includeEndpoints)
            {
                t = i / (float)(_itemCount - 1);
            }
            else
            {
                t = (i + 1) / (float)(_itemCount + 1);
            }

            Vector3 position = Vector3.Lerp(start, end, t) + _positionOffset;
            float scale = Mathf.Lerp(_bottomScale, _topScale, t);

            item.position = position;
            item.localScale = new Vector3(scale, scale, 1f);

            if (_alignToLine)
            {
                item.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private Transform CreateInstance(int index)
    {
        GameObject go;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            go = PrefabUtility.InstantiatePrefab(_itemPrefab, transform) as GameObject;
            if (go == null)
                go = Instantiate(_itemPrefab, transform);

            Undo.RegisterCreatedObjectUndo(go, "Create Gradient Item");
        }
        else
        {
            go = Instantiate(_itemPrefab, transform);
        }
#else
        go = Instantiate(_itemPrefab, transform);
#endif

        go.name = $"{_generatedPrefix}{_itemPrefab.name}_{index:D2}";
        return go.transform;
    }

    private void DestroyObject(GameObject go)
    {
        if (go == null)
            return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Undo.DestroyObjectImmediate(go);
        }
        else
        {
            Destroy(go);
        }
#else
        Destroy(go);
#endif
    }
}