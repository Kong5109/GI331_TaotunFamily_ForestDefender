using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Detects taps on placed towers via TowerPlacement grid lookup, displays a reusable range circle,
/// and notifies listeners when the selected tower changes.
/// </summary>
public class TowerSelectionController : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("References")]
    [field: SerializeField] public TowerPlacement PlacementSystem { get; private set; }

    [field: Header("Range Indicator")]
    [field: SerializeField] public Color RangeColor { get; private set; } = new Color(0.25f, 0.85f, 1f, 0.85f);

    public TowerSystem SelectedTower { get; private set; }

    public event Action<TowerSystem> OnTowerSelected;

    private const int CircleSegments = 48;
    private const int RangeSortingOrder = 45;
    private const float RangeLineWidth = 0.06f;
    private const float ZeroValue = 0f;
    private const string RangeShaderName = "Sprites/Default";

    private Camera _mainCamera;
    private LineRenderer _rangeLineRenderer;
    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (PlacementSystem == null)
        {
            PlacementSystem = FindAnyObjectByType<TowerPlacement>(FindObjectsInactive.Include);
        }

        _mainCamera = Camera.main;
        InitializeRangeIndicator();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void Update()
    {
        if (Time.timeScale <= ZeroValue)
        {
            if (SelectedTower != null)
            {
                ClearSelection();
            }
            return;
        }

        if (PlacementSystem != null && PlacementSystem.isDragTower)
        {
            if (SelectedTower != null)
            {
                ClearSelection();
            }
            return;
        }

        HandlePointerSelection();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        ClearSelection();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Selects a placed tower, displays its attack range circle, and notifies observers.
    /// </summary>
    public void SelectTower(TowerSystem tower)
    {
        if (tower == null)
        {
            ClearSelection();
            return;
        }

        SelectedTower = tower;
        UpdateRangeIndicator(tower);
        OnTowerSelected?.Invoke(SelectedTower);
    }

    /// <summary>
    /// Clears the current tower selection and hides the range circle.
    /// </summary>
    public void ClearSelection()
    {
        if (SelectedTower == null && (_rangeLineRenderer == null || !_rangeLineRenderer.gameObject.activeSelf))
        {
            return;
        }

        SelectedTower = null;
        if (_rangeLineRenderer != null)
        {
            _rangeLineRenderer.gameObject.SetActive(false);
        }

        OnTowerSelected?.Invoke(null);
    }
    #endregion

    #region Private Methods
    private void InitializeRangeIndicator()
    {
        GameObject rangeObj = new GameObject("SelectedTowerRangeIndicator");
        rangeObj.transform.SetParent(transform, false);

        _rangeLineRenderer = rangeObj.AddComponent<LineRenderer>();
        _rangeLineRenderer.useWorldSpace = false;
        _rangeLineRenderer.loop = true;
        _rangeLineRenderer.positionCount = CircleSegments;
        _rangeLineRenderer.startWidth = RangeLineWidth;
        _rangeLineRenderer.endWidth = RangeLineWidth;
        _rangeLineRenderer.sortingOrder = RangeSortingOrder;
        _rangeLineRenderer.startColor = RangeColor;
        _rangeLineRenderer.endColor = RangeColor;

        Shader lineShader = Shader.Find(RangeShaderName);
        if (lineShader != null)
        {
            _rangeLineRenderer.material = new Material(lineShader);
        }

        rangeObj.SetActive(false);
    }

    private void HandlePointerSelection()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointer.deviceId))
        {
            return;
        }

        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null) return;
        }

        Vector2 screenPos = pointer.position.ReadValue();
        Vector3 worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));

        if (PlacementSystem != null && PlacementSystem.TryGetTowerAtWorldPosition(worldPos, out TowerSystem tower))
        {
            SelectTower(tower);
        }
        else if (SelectedTower != null)
        {
            ClearSelection();
        }
    }

    private void UpdateRangeIndicator(TowerSystem tower)
    {
        if (_rangeLineRenderer == null || tower == null) return;

        _rangeLineRenderer.transform.position = tower.transform.position;

        float radius = Mathf.Max(ZeroValue, tower.Range);
        float angleStep = (Mathf.PI * 2f) / CircleSegments;
        for (int i = 0; i < CircleSegments; i++)
        {
            float angle = i * angleStep;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;
            _rangeLineRenderer.SetPosition(i, new Vector3(x, y, ZeroValue));
        }

        _rangeLineRenderer.startColor = RangeColor;
        _rangeLineRenderer.endColor = RangeColor;
        _rangeLineRenderer.gameObject.SetActive(true);
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnBuffStatsChanged += HandleBuffStatsChanged;
        }

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnBuffStatsChanged -= HandleBuffStatsChanged;
        }

        _isSubscribed = false;
    }

    private void HandleBuffStatsChanged()
    {
        if (SelectedTower != null)
        {
            UpdateRangeIndicator(SelectedTower);
        }
    }
    #endregion
}
