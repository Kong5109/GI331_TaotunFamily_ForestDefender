using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI slot template representing a single TowerMetaUpgradeSO entry.
/// </summary>
public class TowerMetaUpgradeSlotUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Image IconImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI NameText { get; private set; }
    [field: SerializeField] public TextMeshProUGUI BonusDamageText { get; private set; }
    [field: SerializeField] public TextMeshProUGUI CostText { get; private set; }
    [field: SerializeField] public Button UpgradeButton { get; private set; }

    public TowerMetaUpgradeSO UpgradeData { get; private set; }

    public event Action<TowerMetaUpgradeSO> OnUpgradeRequested;

    private const string MaxLevelLabel = "MAX";
    private const string BonusDamageFormat = "+{0:0.##}%";
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        if (UpgradeButton != null)
        {
            UpgradeButton.onClick.AddListener(HandleUpgradeButtonClicked);
        }
    }

    private void OnDisable()
    {
        if (UpgradeButton != null)
        {
            UpgradeButton.onClick.RemoveListener(HandleUpgradeButtonClicked);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Initializes static tower display fields from the given TowerMetaUpgradeSO.
    /// </summary>
    public void Initialize(TowerMetaUpgradeSO upgradeData)
    {
        UpgradeData = upgradeData;
        if (UpgradeData == null) return;

        TowerSO baseTower = UpgradeData.BaseTowerData;
        if (baseTower == null) return;

        if (IconImage != null)
        {
            IconImage.sprite = baseTower.Icon;
        }

        if (NameText != null)
        {
            NameText.text = baseTower.TowerName;
        }
    }

    /// <summary>
    /// Updates dynamic bonus damage, cost text, and upgrade button state.
    /// </summary>
    public void Refresh(int currentLevel, int currentGem)
    {
        if (UpgradeData == null) return;

        float bonusDamagePercent = UpgradeData.GetDamageBonusPercent(currentLevel);
        if (BonusDamageText != null)
        {
            BonusDamageText.text = string.Format(BonusDamageFormat, bonusDamagePercent);
        }

        bool isMaxLevel = UpgradeData.IsMaxLevel(currentLevel);
        int upgradeCost = UpgradeData.GetUpgradeCost(currentLevel);

        if (CostText != null)
        {
            CostText.text = isMaxLevel ? MaxLevelLabel : upgradeCost.ToString();
        }

        if (UpgradeButton != null)
        {
            bool canAfford = currentGem >= upgradeCost;
            UpgradeButton.interactable = !isMaxLevel && canAfford;
        }
    }
    #endregion

    #region Private Methods
    private void HandleUpgradeButtonClicked()
    {
        if (UpgradeData == null) return;

        OnUpgradeRequested?.Invoke(UpgradeData);
    }
    #endregion
}

