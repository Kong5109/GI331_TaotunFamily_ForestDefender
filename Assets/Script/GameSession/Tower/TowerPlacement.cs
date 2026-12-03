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

    public bool isDragTower { get; private set; }
    public int SelectTowerIndex { get; private set; } = InvalidIndex;

    public event Action<TowerSO, int> OnTowerPlaced;

    private const float ZeroValue = 0f;
    private const float ZeroAngle = 0f;
    private const float DefaultInitialLevel = 1f;
    private const int InvalidIndex = -1;
    private const int FirstIndex = 0;
    private const int ZeroCost = 0;
    private const int GhostSortingOrder = 50;

    private Camera mainCamera;
    private GameObject ghostPreviewObject;
    private SpriteRenderer ghostSpriteRenderer;
    private Vector3 currentSnappedPosition;
    private Vector2 lastScreenPosition;
    private bool isCurrentPlacementValid;
    private readonly HashSet<Vector2Int> occupiedCells = new();
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        mainCamera = Camera.main;
        InitializeGhostPreview();
    }

    private void Start()
    {
        StartRandomTower();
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

        for (int i = 0; i < TowerSlotUI.Count; i++)
        {
            GameObject slotObj = TowerSlotUI[i];
            if (slotObj == null) continue;

            if (i < randomTowers.Count)
            {
                slotObj.SetActive(true);
                TowerSO towerData = randomTowers[i];

                SetupSlotVisuals(slotObj, towerData);
                SetupSlotInteraction(slotObj, i);
            }
            else
            {
                slotObj.SetActive(false);
            }
        }
    }

    public void OnSlotPointerDown(int slotIndex, Vector2 screenPosition)
    {
        if (slotIndex < FirstIndex || slotIndex >= randomTowers.Count) return;

        SelectTowerIndex = slotIndex;
        isDragTower = true;

        TowerSO selectedTower = randomTowers[SelectTowerIndex];
        Sprite ghostSprite = selectedTower.Icon != null ? selectedTower.Icon : DefaultIcon;

        if (ghostSprite == null && selectedTower.TowerPrefab != null)
        {
            if (selectedTower.TowerPrefab.TryGetComponent<SpriteRenderer>(out var prefabRenderer))
            {
                ghostSprite = prefabRenderer.sprite;
            }
        }

        ghostSpriteRenderer.sprite = ghostSprite;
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
    }

    public void PlaceTower()
    {
        if (!isDragTower) return;

        if (isCurrentPlacementValid && SelectTowerIndex >= FirstIndex && SelectTowerIndex < randomTowers.Count)
        {
            TowerSO towerData = randomTowers[SelectTowerIndex];
            if (towerData != null && towerData.TowerPrefab != null && TryPayTowerCost(towerData.Cost))
            {
                occupiedCells.Add(WorldToGridCell(currentSnappedPosition));
                GameObject spawnedTower = Instantiate(towerData.TowerPrefab, currentSnappedPosition, Quaternion.identity);

                float initialLevel = DefaultInitialLevel;
                if (spawnedTower.TryGetComponent<TowerSystem>(out var towerSystem))
                {
                    initialLevel = PlayerSaveDataController.HasInstance
                        ? PlayerSaveDataController.Instance.GetTowerLevel(towerData)
                        : DefaultInitialLevel;
                    towerSystem.Initialize(towerData, initialLevel);
                }

                OnTowerPlaced?.Invoke(towerData, Mathf.RoundToInt(initialLevel));
            }
        }

        CancelPlacement();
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
        ghostPreviewObject.SetActive(false);
    }

    private void SetupSlotVisuals(GameObject slotObj, TowerSO towerData)
    {
        Button button = slotObj.GetComponent<Button>();
        Image buttonImage = button != null ? button.image : slotObj.GetComponent<Image>();

        if (buttonImage != null)
        {
            buttonImage.sprite = towerData.Icon != null ? towerData.Icon : DefaultIcon;
        }

        TextMeshProUGUI tmpText = slotObj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmpText != null)
        {
            tmpText.text = towerData.Cost.ToString();
            return;
        }

        Text legacyText = slotObj.GetComponentInChildren<Text>(true);
        if (legacyText != null)
        {
            legacyText.text = towerData.Cost.ToString();
        }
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
