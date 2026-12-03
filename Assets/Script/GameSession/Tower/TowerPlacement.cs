using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerPlacement : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Tower Database & Slots")]
    [field: SerializeField] public List<TowerSO> TowersStocks { get; private set; } = new();
    [field: SerializeField] public List<TowerSO> randomTowers { get; private set; } = new();
    [field: SerializeField] public List<GameObject> TowerSlotUI { get; private set; } = new();
    [field: SerializeField] public Sprite DefaultIcon { get; private set; }

    [field: Header("Grid Snapping Settings")]
    [field: SerializeField] public Vector2 GridCellSize { get; private set; } = Vector2.one;
    [field: SerializeField] public Vector2 GridOffset { get; private set; } = new Vector2(0.5f, 0.5f);
    [field: SerializeField] public Vector2 OverlapBoxSize { get; private set; } = new Vector2(0.9f, 0.9f);
    [field: SerializeField] public LayerMask UnplaceableLayer { get; private set; }

    [field: Header("Ghost Preview Colors")]
    [field: SerializeField] public Color ValidColor { get; private set; } = new Color(0f, 1f, 0f, 0.6f);
    [field: SerializeField] public Color InvalidColor { get; private set; } = new Color(1f, 0f, 0f, 0.6f);

    [field: Header("Slot Affordability Colors")]
    [field: SerializeField] public Color AffordableCostColor { get; private set; } = new Color(1f, 0.84f, 0.15f, 1f);
    [field: SerializeField] public Color UnaffordableCostColor { get; private set; } = new Color(1f, 0.28f, 0.28f, 1f);
    [field: SerializeField] public Color AffordableIconColor { get; private set; } = Color.white;
    [field: SerializeField] public Color UnaffordableIconColor { get; private set; } = new Color(0.45f, 0.45f, 0.45f, 0.65f);

    [field: Header("Range Indicator")]
    [field: SerializeField] public Color RangeValidColor { get; private set; } = new Color(0.2f, 0.95f, 0.55f, 0.75f);
    [field: SerializeField] public Color RangeInvalidColor { get; private set; } = new Color(1f, 0.25f, 0.25f, 0.75f);

    public bool isDragTower { get; private set; }
    public int SelectTowerIndex { get; private set; } = InvalidIndex;

    public event Action<TowerSO, int> OnTowerPlaced;
    public event Action<Vector3> OnTowerPlacedAtPosition;

    private struct SlotViewCache
    {
        public Button Button;
        public Image IconImage;
        public TextMeshProUGUI TmpCostText;
        public Text LegacyCostText;
    }

    private const float ZeroValue = 0f;
    private const float ZeroAngle = 0f;
    private const float DefaultInitialLevel = 1f;
    private const int InvalidIndex = -1;
    private const int FirstIndex = 0;
    private const int ZeroCost = 0;
    private const int GhostSortingOrder = 50;
    private const int RangeSortingOrder = 49;
    private const int RangeCircleSegments = 48;
    private const float RangeLineWidth = 0.06f;
    private const float PercentDivisor = 100f;
    private const float BaseMultiplier = 1f;
    private const string RangeShaderName = "Sprites/Default";
    private const string CostTextObjectName = "Cost (Text)";
    private const string NameTextObjectName = "Name (Text)";

    private Camera mainCamera;
    private GameObject ghostPreviewObject;
    private SpriteRenderer ghostSpriteRenderer;
    private LineRenderer rangeLineRenderer;
    private Vector3 currentSnappedPosition;
    private Vector2 lastScreenPosition;
    private bool isCurrentPlacementValid;
    private bool isGoldSubscribed;
    private readonly HashSet<Vector2Int> occupiedCells = new();
    private readonly Dictionary<Vector2Int, TowerSystem> placedTowersByCell = new();
    private readonly List<SlotViewCache> slotViewCaches = new();
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        mainCamera = Camera.main;
        InitializeGhostPreview();
    }

    private void OnEnable()
    {
        SubscribeGoldEvents();
        RefreshSlotAffordability(GetCurrentGold());
    }

    private void Start()
    {
        SubscribeGoldEvents();
        StartRandomTower();
    }

    private void OnDisable()
    {
        UnsubscribeGoldEvents();
    }

    private void OnDrawGizmosSelected()
    {
        if (!isDragTower) return;

        Gizmos.color = isCurrentPlacementValid ? Color.green : Color.red;
        Gizmos.DrawWireCube(currentSnappedPosition, new Vector3(OverlapBoxSize.x, OverlapBoxSize.y, ZeroValue));
    }
    #endregion

    #region Public Methods
    public void StartRandomTower()
    {
        randomTowers.Clear();

        if (TowersStocks == null || TowersStocks.Count == 0) return;

        List<TowerSO> availablePool = new(TowersStocks);
        int targetCount = Mathf.Min(TowerSlotUI.Count, availablePool.Count);

        for (int i = 0; i < targetCount; i++)
        {
            int randomIndex = UnityEngine.Random.Range(FirstIndex, availablePool.Count);
            randomTowers.Add(availablePool[randomIndex]);
            availablePool.RemoveAt(randomIndex);
        }

        SetUpTowerSlotUI();
    }

    public void SetUpTowerSlotUI()
    {
        if (TowerSlotUI == null) return;

        slotViewCaches.Clear();

        for (int i = 0; i < TowerSlotUI.Count; i++)
        {
            GameObject slotObj = TowerSlotUI[i];
            if (slotObj == null)
            {
                slotViewCaches.Add(default);
                continue;
            }

            if (i < randomTowers.Count)
            {
                slotObj.SetActive(true);
                TowerSO towerData = randomTowers[i];

                SetupSlotVisuals(slotObj, towerData);
                SetupSlotInteraction(slotObj, i);
            }
            else
            {
                slotViewCaches.Add(default);
                slotObj.SetActive(false);
            }
        }

        RefreshSlotAffordability(GetCurrentGold());
    }

    public void OnSlotPointerDown(int slotIndex, Vector2 screenPosition)
    {
        if (slotIndex < FirstIndex || slotIndex >= randomTowers.Count) return;

        TowerSO selectedTower = randomTowers[slotIndex];
        if (selectedTower == null || !CanAffordTowerCost(selectedTower.Cost)) return;

        SelectTowerIndex = slotIndex;
        isDragTower = true;
        Sprite ghostSprite = selectedTower.Icon != null ? selectedTower.Icon : DefaultIcon;

        if (ghostSprite == null && selectedTower.TowerPrefab != null)
        {
            if (selectedTower.TowerPrefab.TryGetComponent<SpriteRenderer>(out var prefabRenderer))
            {
                ghostSprite = prefabRenderer.sprite;
            }
        }

        ghostSpriteRenderer.sprite = ghostSprite;
        UpdateRangeIndicatorRadius(GetEffectiveTowerRange(selectedTower));
        ghostPreviewObject.SetActive(true);

        DragGridSnap(screenPosition);
    }

    public void OnSlotDrag(Vector2 screenPosition)
    {
        if (!isDragTower) return;

        DragGridSnap(screenPosition);
    }

    public void OnSlotPointerUp(Vector2 screenPosition)
    {
        if (!isDragTower) return;

        DragGridSnap(screenPosition);
        PlaceTower();
    }

    public void DragGridSnap()
    {
        DragGridSnap(lastScreenPosition);
    }

    public void DragGridSnap(Vector2 screenPosition)
    {
        lastScreenPosition = screenPosition;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        Vector3 screenPos3D = new Vector3(screenPosition.x, screenPosition.y, -mainCamera.transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos3D);

        currentSnappedPosition = CalculateSnappedPosition(worldPos);
        ghostPreviewObject.transform.position = currentSnappedPosition;

        isCurrentPlacementValid = CheckPlacementValidity(currentSnappedPosition);
        ghostSpriteRenderer.color = isCurrentPlacementValid ? ValidColor : InvalidColor;
        UpdateRangeIndicatorColor(isCurrentPlacementValid);
    }

    public void PlaceTower()
    {
        if (!isDragTower) return;

        if (isCurrentPlacementValid && SelectTowerIndex >= FirstIndex && SelectTowerIndex < randomTowers.Count)
        {
            TowerSO towerData = randomTowers[SelectTowerIndex];
            if (towerData != null && towerData.TowerPrefab != null && TryPayTowerCost(towerData.Cost))
            {
                Vector2Int placedCell = WorldToGridCell(currentSnappedPosition);
                occupiedCells.Add(placedCell);
                GameObject spawnedTower = Instantiate(towerData.TowerPrefab, currentSnappedPosition, Quaternion.identity);

                float initialLevel = DefaultInitialLevel;
                if (spawnedTower.TryGetComponent<TowerSystem>(out var towerSystem))
                {
                    initialLevel = PlayerSaveDataController.HasInstance
                        ? PlayerSaveDataController.Instance.GetTowerLevel(towerData)
                        : DefaultInitialLevel;
                    towerSystem.Initialize(towerData, initialLevel);
                    placedTowersByCell[placedCell] = towerSystem;
                }

                OnTowerPlaced?.Invoke(towerData, Mathf.RoundToInt(initialLevel));
                OnTowerPlacedAtPosition?.Invoke(currentSnappedPosition);
            }
        }

        CancelPlacement();
    }

    public bool TryGetTowerAtWorldPosition(Vector3 worldPos, out TowerSystem tower)
    {
        Vector2Int cell = WorldToGridCell(worldPos);
        return placedTowersByCell.TryGetValue(cell, out tower) && tower != null;
    }

    public void CancelPlacement()
    {
        isDragTower = false;
        SelectTowerIndex = InvalidIndex;

        if (ghostPreviewObject != null)
        {
            ghostPreviewObject.SetActive(false);
        }
    }

    public void ReleaseCell(Vector3 worldPosition)
    {
        occupiedCells.Remove(WorldToGridCell(worldPosition));
    }
    #endregion

    #region Private Methods
    private void InitializeGhostPreview()
    {
        ghostPreviewObject = new GameObject("GhostPreview");
        ghostPreviewObject.transform.SetParent(transform);
        ghostSpriteRenderer = ghostPreviewObject.AddComponent<SpriteRenderer>();
        ghostSpriteRenderer.sortingOrder = GhostSortingOrder;

        GameObject rangeObj = new GameObject("RangeIndicator");
        rangeObj.transform.SetParent(ghostPreviewObject.transform, false);
        rangeLineRenderer = rangeObj.AddComponent<LineRenderer>();
        rangeLineRenderer.useWorldSpace = false;
        rangeLineRenderer.loop = true;
        rangeLineRenderer.positionCount = RangeCircleSegments;
        rangeLineRenderer.startWidth = RangeLineWidth;
        rangeLineRenderer.endWidth = RangeLineWidth;
        rangeLineRenderer.sortingOrder = RangeSortingOrder;
        Shader lineShader = Shader.Find(RangeShaderName);
        if (lineShader != null)
        {
            rangeLineRenderer.material = new Material(lineShader);
        }

        ghostPreviewObject.SetActive(false);
    }

    private float GetEffectiveTowerRange(TowerSO towerData)
    {
        if (towerData == null) return ZeroValue;

        float buffPercent = GameSession.Instance != null ? GameSession.Instance.BuffRange : ZeroValue;
        return Mathf.Max(ZeroValue, towerData.Range * (BaseMultiplier + (buffPercent / PercentDivisor)));
    }

    private void UpdateRangeIndicatorRadius(float radius)
    {
        if (rangeLineRenderer == null) return;

        float angleStep = (Mathf.PI * 2f) / RangeCircleSegments;
        for (int i = 0; i < RangeCircleSegments; i++)
        {
            float angle = i * angleStep;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;
            rangeLineRenderer.SetPosition(i, new Vector3(x, y, ZeroValue));
        }
    }

    private void UpdateRangeIndicatorColor(bool isValid)
    {
        if (rangeLineRenderer == null) return;

        Color targetColor = isValid ? RangeValidColor : RangeInvalidColor;
        rangeLineRenderer.startColor = targetColor;
        rangeLineRenderer.endColor = targetColor;
    }

    private void SetupSlotVisuals(GameObject slotObj, TowerSO towerData)
    {
        Button button = slotObj.GetComponent<Button>();
        Image buttonImage = button != null ? button.image : slotObj.GetComponent<Image>();

        if (buttonImage != null)
        {
            buttonImage.sprite = towerData.Icon != null ? towerData.Icon : DefaultIcon;
        }

        Transform nameTr = slotObj.transform.Find(NameTextObjectName);
        if (nameTr != null && nameTr.TryGetComponent<TextMeshProUGUI>(out var nameTmp))
        {
            nameTmp.text = towerData.TowerName;
        }

        Transform costTr = slotObj.transform.Find(CostTextObjectName);
        TextMeshProUGUI tmpText = costTr != null
            ? costTr.GetComponent<TextMeshProUGUI>()
            : slotObj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmpText != null)
        {
            tmpText.text = towerData.Cost.ToString();
        }

        Text legacyText = tmpText == null ? slotObj.GetComponentInChildren<Text>(true) : null;
        if (legacyText != null)
        {
            legacyText.text = towerData.Cost.ToString();
        }

        slotViewCaches.Add(new SlotViewCache
        {
            Button = button,
            IconImage = buttonImage,
            TmpCostText = tmpText,
            LegacyCostText = legacyText
        });
    }

    private void SubscribeGoldEvents()
    {
        if (isGoldSubscribed || GameSession.Instance == null) return;

        GameSession.Instance.OnGoldChanged += HandleGoldChanged;
        isGoldSubscribed = true;
    }

    private void UnsubscribeGoldEvents()
    {
        if (!isGoldSubscribed) return;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnGoldChanged -= HandleGoldChanged;
        }

        isGoldSubscribed = false;
    }

    private void HandleGoldChanged(int currentGold)
    {
        RefreshSlotAffordability(currentGold);
    }

    private void RefreshSlotAffordability(int currentGold)
    {
        int count = Mathf.Min(slotViewCaches.Count, randomTowers.Count);
        for (int i = 0; i < count; i++)
        {
            TowerSO towerData = randomTowers[i];
            if (towerData == null) continue;

            SlotViewCache cache = slotViewCaches[i];
            bool canAfford = towerData.Cost <= ZeroCost || currentGold >= towerData.Cost;

            if (cache.Button != null)
            {
                cache.Button.interactable = canAfford;
            }

            if (cache.IconImage != null)
            {
                cache.IconImage.color = canAfford ? AffordableIconColor : UnaffordableIconColor;
            }

            Color targetCostColor = canAfford ? AffordableCostColor : UnaffordableCostColor;
            if (cache.TmpCostText != null)
            {
                cache.TmpCostText.color = targetCostColor;
            }
            else if (cache.LegacyCostText != null)
            {
                cache.LegacyCostText.color = targetCostColor;
            }
        }
    }

    private int GetCurrentGold()
    {
        return GameSession.Instance != null ? GameSession.Instance.CurrentGold : ZeroCost;
    }

    private bool CanAffordTowerCost(int cost)
    {
        if (cost <= ZeroCost) return true;

        return GameSession.Instance != null && GameSession.Instance.CurrentGold >= cost;
    }

    private void SetupSlotInteraction(GameObject slotObj, int slotIndex)
    {
        if (!slotObj.TryGetComponent<TowerSlotUI>(out var slotHandler))
        {
            slotHandler = slotObj.AddComponent<TowerSlotUI>();
        }

        slotHandler.Initialize(slotIndex, this);
    }

    private Vector3 CalculateSnappedPosition(Vector3 worldPos)
    {
        float cellX = GridCellSize.x > ZeroValue ? GridCellSize.x : Vector2.one.x;
        float cellY = GridCellSize.y > ZeroValue ? GridCellSize.y : Vector2.one.y;

        float snappedX = Mathf.Floor(worldPos.x / cellX) * cellX + GridOffset.x;
        float snappedY = Mathf.Floor(worldPos.y / cellY) * cellY + GridOffset.y;

        return new Vector3(snappedX, snappedY, ZeroValue);
    }

    private bool CheckPlacementValidity(Vector3 position)
    {
        if (!HasEnoughGoldForSelectedTower()) return false;
        if (occupiedCells.Contains(WorldToGridCell(position))) return false;

        Collider2D hit = Physics2D.OverlapBox(position, OverlapBoxSize, ZeroAngle, UnplaceableLayer);
        return hit == null;
    }

    private Vector2Int WorldToGridCell(Vector3 worldPosition)
    {
        float cellX = GridCellSize.x > ZeroValue ? GridCellSize.x : Vector2.one.x;
        float cellY = GridCellSize.y > ZeroValue ? GridCellSize.y : Vector2.one.y;

        int gridX = Mathf.RoundToInt((worldPosition.x - GridOffset.x) / cellX);
        int gridY = Mathf.RoundToInt((worldPosition.y - GridOffset.y) / cellY);
        return new Vector2Int(gridX, gridY);
    }

    private bool HasEnoughGoldForSelectedTower()
    {
        if (SelectTowerIndex < FirstIndex || SelectTowerIndex >= randomTowers.Count) return false;

        TowerSO towerData = randomTowers[SelectTowerIndex];
        if (towerData == null) return false;
        if (towerData.Cost <= ZeroCost) return true;

        return GameSession.Instance != null && GameSession.Instance.CurrentGold >= towerData.Cost;
    }

    private bool TryPayTowerCost(int cost)
    {
        if (cost <= ZeroCost) return true;

        return GameSession.Instance != null && GameSession.Instance.TrySpendGold(cost);
    }
    #endregion
}
