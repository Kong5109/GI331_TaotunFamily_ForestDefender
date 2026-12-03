using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns upgrade slot UI from a template using PlayerSaveDataController.TowerUpgrades,
/// displays player Gems, and handles Gem spending when upgrading towers.
/// </summary>
public class TowerMetaUpgradeController : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Transform SlotHolder { get; private set; }
    [field: SerializeField] public TowerMetaUpgradeSlotUI SlotTemplate { get; private set; }
    [field: SerializeField] public TextMeshProUGUI PlayerGemText { get; private set; }
    [field: SerializeField] public ScrollRect UpgradeScrollRect { get; private set; }

    private const float ScrollTopNormalizedPosition = 1f;
    private const string GemDisplayFormat = "GEM : {0:N0}";

    private readonly List<TowerMetaUpgradeSlotUI> _spawnedSlots = new();
    private bool _isSubscribed;
    private bool _suppressEventRefresh;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (SlotTemplate != null && SlotTemplate.gameObject.scene.IsValid())
        {
            SlotTemplate.gameObject.SetActive(false);
        }

        BuildUpgradeSlots();
    }

    private void OnEnable()
    {
        SubscribeEvents();
        RefreshAllUI();
        ResetScrollPosition();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Instantiates upgrade slots for every TowerMetaUpgradeSO registered in PlayerSaveDataController.
    /// </summary>
    public void BuildUpgradeSlots()
    {
        if (SlotTemplate == null || SlotHolder == null) return;

        ClearSpawnedSlots();

        IReadOnlyList<TowerMetaUpgradeSO> upgrades = PlayerSaveDataController.Instance.TowerUpgrades;
        for (int i = 0; i < upgrades.Count; i++)
        {
            TowerMetaUpgradeSO upgradeData = upgrades[i];
            if (upgradeData == null) continue;

            TowerMetaUpgradeSlotUI newSlot = Instantiate(SlotTemplate, SlotHolder);
            newSlot.gameObject.SetActive(true);
            newSlot.Initialize(upgradeData);
            _spawnedSlots.Add(newSlot);
        }

        if (_isSubscribed)
        {
            SubscribeSlotList();
        }
    }

    /// <summary>
    /// Refreshes player Gem text and all spawned upgrade slots from PlayerSaveDataController.
    /// </summary>
    public void RefreshAllUI()
    {
        PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
        int currentGem = saveController.Gem;

        if (PlayerGemText != null)
        {
            PlayerGemText.text = string.Format(GemDisplayFormat, currentGem);
        }

        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            TowerMetaUpgradeSlotUI slot = _spawnedSlots[i];
            if (slot == null || slot.UpgradeData == null) continue;

            int currentLevel = saveController.GetTowerLevel(slot.UpgradeData.TowerId);
            slot.Refresh(currentLevel, currentGem);
        }
    }

    /// <summary>
    /// Resets the upgrade ScrollRect back to the top.
    /// </summary>
    public void ResetScrollPosition()
    {
        if (UpgradeScrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        UpgradeScrollRect.verticalNormalizedPosition = ScrollTopNormalizedPosition;
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        SubscribeSlotList();

        PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
        saveController.OnGemChanged += HandleGemChanged;
        saveController.OnTowerLevelChanged += HandleTowerLevelChanged;
        saveController.OnDataCleared += HandleDataCleared;
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        UnsubscribeSlotList();

        if (PlayerSaveDataController.HasInstance)
        {
            PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
            saveController.OnGemChanged -= HandleGemChanged;
            saveController.OnTowerLevelChanged -= HandleTowerLevelChanged;
            saveController.OnDataCleared -= HandleDataCleared;
        }

        _isSubscribed = false;
    }

    private void SubscribeSlotList()
    {
        UnsubscribeSlotList();

        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                _spawnedSlots[i].OnUpgradeRequested += HandleUpgradeRequested;
            }
        }
    }

    private void UnsubscribeSlotList()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                _spawnedSlots[i].OnUpgradeRequested -= HandleUpgradeRequested;
            }
        }
    }

    private void ClearSpawnedSlots()
    {
        UnsubscribeSlotList();

        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                Destroy(_spawnedSlots[i].gameObject);
            }
        }

        _spawnedSlots.Clear();
    }

    private void HandleUpgradeRequested(TowerMetaUpgradeSO upgradeData)
    {
        if (upgradeData == null) return;

        _suppressEventRefresh = true;
        bool upgraded = PlayerSaveDataController.Instance.TryUpgradeTower(upgradeData);
        _suppressEventRefresh = false;

        if (upgraded)
        {
            RefreshAllUI();
        }
    }

    private void HandleGemChanged(int _)
    {
        if (_suppressEventRefresh) return;

        RefreshAllUI();
    }

    private void HandleTowerLevelChanged(string _, int __)
    {
        if (_suppressEventRefresh) return;

        RefreshAllUI();
    }

    private void HandleDataCleared()
    {
        if (_suppressEventRefresh) return;

        RefreshAllUI();
    }
    #endregion
}
