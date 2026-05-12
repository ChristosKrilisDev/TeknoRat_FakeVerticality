using UnityEngine;
using UnityEngine.U2D;

[ExecuteAlways]
[RequireComponent(typeof(SpriteShapeController))]
public class LockSpriteShapeBottomEdge : MonoBehaviour
{
    [Header("Point Indices In The Spline")]
    [Tooltip("Index of the bottom-left point in the SpriteShape spline")]
    [SerializeField] private int _bottomLeftIndex = 0;

    [Tooltip("Index of the bottom-right point in the SpriteShape spline")]
    [SerializeField] private int _bottomRightIndex = 1;

    [Header("Lock Mode")]
    [Tooltip("If true, use world anchor transforms. If false, use local positions below.")]
    [SerializeField] private bool _useWorldAnchors = true;

    [Header("World Anchors")]
    [SerializeField] private Transform _bottomLeftAnchor;
    [SerializeField] private Transform _bottomRightAnchor;

    [Header("Fallback Local Positions")]
    [SerializeField] private Vector3 _bottomLeftLocalPosition = new(-2f, -1f, 0f);
    [SerializeField] private Vector3 _bottomRightLocalPosition = new(2f, -1f, 0f);

    [Header("Tangents")]
    [SerializeField] private bool _lockTangents = true;
    [SerializeField] private Vector3 _leftTangent = new(0.5f, 0f, 0f);
    [SerializeField] private Vector3 _rightTangent = new(-0.5f, 0f, 0f);

    private SpriteShapeController _spriteShapeController;
    private Spline _spline;

    private void Awake()
    {
        Cache();
        ApplyLock();
    }

    private void OnEnable()
    {
        Cache();
        ApplyLock();
    }

    private void LateUpdate()
    {
        ApplyLock();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        Cache();
        ApplyLock();
    }
#endif

    private void Cache()
    {
        if (_spriteShapeController == null)
            _spriteShapeController = GetComponent<SpriteShapeController>();

        if (_spriteShapeController != null)
            _spline = _spriteShapeController.spline;
    }

    private void ApplyLock()
    {
        if (_spline == null)
            return;

        int pointCount = _spline.GetPointCount();
        if (pointCount <= Mathf.Max(_bottomLeftIndex, _bottomRightIndex))
        {
            Debug.LogWarning(
                $"[{nameof(LockSpriteShapeBottomEdge)}] Invalid spline indices. " +
                $"Spline has {pointCount} points, but bottom indices are {_bottomLeftIndex} and {_bottomRightIndex}.",
                this
            );
            return;
        }

        Vector3 localBL;
        Vector3 localBR;

        if (_useWorldAnchors)
        {
            if (_bottomLeftAnchor == null || _bottomRightAnchor == null)
                return;

            localBL = transform.InverseTransformPoint(_bottomLeftAnchor.position);
            localBR = transform.InverseTransformPoint(_bottomRightAnchor.position);
        }
        else
        {
            localBL = _bottomLeftLocalPosition;
            localBR = _bottomRightLocalPosition;
        }

        _spline.SetPosition(_bottomLeftIndex, localBL);
        _spline.SetPosition(_bottomRightIndex, localBR);

        if (_lockTangents)
        {
            _spline.SetTangentMode(_bottomLeftIndex, ShapeTangentMode.Continuous);
            _spline.SetLeftTangent(_bottomLeftIndex, -_leftTangent);
            _spline.SetRightTangent(_bottomLeftIndex, _leftTangent);

            _spline.SetTangentMode(_bottomRightIndex, ShapeTangentMode.Continuous);
            _spline.SetLeftTangent(_bottomRightIndex, -_rightTangent);
            _spline.SetRightTangent(_bottomRightIndex, _rightTangent);
        }

        _spriteShapeController.BakeCollider();
        _spriteShapeController.RefreshSpriteShape();
    }
}