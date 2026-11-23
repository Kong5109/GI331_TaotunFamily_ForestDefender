using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI slot template representing a single TowerMetaUpgradeSO entry with progress bar and upgrade button.
/// </summary>
public class TowerMetaUpgradeSlotUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Image IconImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI NameText { get; private set; }
    [field: SerializeField] public TextMeshProUGUI LevelText { get; private set; }
    [field: SerializeField] public TextMeshProUGUI BonusDamageText { get; private set; }
    [field: SerializeField] public Image ProgressFillImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI CostText { get; private set; }
    [field: SerializeField] public Button UpgradeButton { get; private set; }

    [field: Header("Visual State Colors")]
    [field: SerializeField] public Color NormalBarColor { get; private set; } = new Color(0.22f, 0.78f, 0.96f, 1f);
    [field: SerializeField] public Color MaxBarColor { get; private set; } = new Color(1.00f, 0.78f, 0.20f, 1f);
    [field: SerializeField] public Color AffordableCostColor { get; private set; } = Color.white;
    [field: SerializeField] public Color UnaffordableCostColor { get; private set; } = new Color(1.00f, 0.42f, 0.42f, 1f);
    [field: SerializeField] public Color MaxCostColor { get; private set; } = new Color(1.00f, 0.85f, 0.35f, 1f);

    public TowerMetaUpgradeSO UpgradeData { get; private set; }

    public event Action<TowerMetaUpgradeSO> OnUpgradeRequested;

    private const int MinLevel = 0;
    private const int NextLevelStep = 1;
    private const float MinFillAmount = 0f;
    private const float FullFillAmount = 1f;
    private const string MaxLevelLabel = "MAX";
    private const string LevelFormat = "Lv. {0}/{1}";
    private const string BonusDamageUpgradeFormat = "DMG +{0:0.##}% -> +{1:0.##}%";
    private const string BonusDamageMaxFormat = "DMG +{0:0.##}% (MAX)";
    private const string CostFormat = "{0} GEM";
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
            IconImage.preserveAspect = true;
        }

        if (NameText != null)
        {
            NameText.text = baseTower.TowerName;
        }
    }

    /// <summary>
    /// Updates dynamic level, progress bar, bonus damage, cost text, and upgrade button state.
    /// </summary>
    public void Refresh(int currentLevel, int currentGem)
    {
        if (UpgradeData == null) return;

        int maxLevel = Mathf.Max(NextLevelStep, UpgradeData.MaxLevel);
        int clampedLevel = Mathf.Clamp(currentLevel, MinLevel, maxLevel);
        bool isMaxLevel = UpgradeData.IsMaxLevel(clampedLevel);

        UpdateLevelAndProgressBar(clampedLevel, maxLevel, isMaxLevel);
        UpdateBonusDamageText(clampedLevel, isMaxLevel);
        UpdateCostAndButton(clampedLevel, currentGem, isMaxLevel);
    }
    #endregion

    #region Private Methods
    private void UpdateLevelAndProgressBar(int currentLevel, int maxLevel, bool isMaxLevel)
    {
        if (LevelText != null)
        {
            LevelText.text = string.Format(LevelFormat, currentLevel, maxLevel);
        }

        if (ProgressFillImage != null)
        {
            float fillRatio = isMaxLevel ? FullFillAmount : Mathf.Clamp01((float)currentLevel / maxLevel);
            ProgressFillImage.fillAmount = Mathf.Clamp(fillRatio, MinFillAmount, FullFillAmount);
            ProgressFillImage.color = isMaxLevel ? MaxBarColor : NormalBarColor;
        }
    }

    private void UpdateBonusDamageText(int currentLevel, bool isMaxLevel)
    {
        if (BonusDamageText == null) return;

        float currentBonus = UpgradeData.GetDamageBonusPercent(currentLevel);
        if (isMaxLevel)
        {
            BonusDamageText.text = string.Format(BonusDamageMaxFormat, currentBonus);
            return;
        }

        float nextBonus = UpgradeData.GetDamageBonusPercent(currentLevel + NextLevelStep);
        BonusDamageText.text = string.Format(BonusDamageUpgradeFormat, currentBonus, nextBonus);
    }

    private void UpdateCostAndButton(int currentLevel, int currentGem, bool isMaxLevel)
    {
        int upgradeCost = UpgradeData.GetUpgradeCost(currentLevel);
        bool canAfford = !isMaxLevel && currentGem >= upgradeCost;

        if (CostText != null)
        {
            if (isMaxLevel)
            {
                CostText.text = MaxLevelLabel;
                CostText.color = MaxCostColor;
            }
            else
            {
                CostText.text = string.Format(CostFormat, upgradeCost);
                CostText.color = canAfford ? AffordableCostColor : UnaffordableCostColor;
            }
        }

        if (UpgradeButton != null)
        {
            UpgradeButton.interactable = canAfford;
        }
    }

    private void HandleUpgradeButtonClicked()
    {
        if (UpgradeData == null) return;

        OnUpgradeRequested?.Invoke(UpgradeData);
    }
    #endregion
}
