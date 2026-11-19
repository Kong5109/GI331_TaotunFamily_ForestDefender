using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Spawns upgrade slot UI from a template using PlayerSaveDataController.TowerUpgrades
/// and handles Gem spending when upgrading towers.
/// </summary>
public class TowerMetaUpgradeController : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Transform SlotHolder { get; private set; }
    [field: SerializeField] public TowerMetaUpgradeSlotUI SlotTemplate { get; private set; }
    [field: SerializeField] public TextMeshProUGUI PlayerGemText { get; private set; }

    private readonly List<TowerMetaUpgradeSlotUI> _spawnedSlots = new();
    private bool _isSubscribed;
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

        if (isActiveAndEnabled)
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
            PlayerGemText.text = currentGem.ToString();
        }

        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            TowerMetaUpgradeSlotUI slot = _spawnedSlots[i];
            if (slot == null || slot.UpgradeData == null) continue;

            int currentLevel = saveController.GetTowerLevel(slot.UpgradeData.TowerId);
            slot.Refresh(currentLevel, currentGem);
        }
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
        }

        _isSubscribed = false;
    }

    private void SubscribeSlotList()
    {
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

        PlayerSaveDataController.Instance.TryUpgradeTower(upgradeData);
    }

    private void HandleGemChanged(int _)
    {
        RefreshAllUI();
    }

    private void HandleTowerLevelChanged(string _, int __)
    {
        RefreshAllUI();
    }
    #endregion
}
