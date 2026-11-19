using UnityEngine;

/// <summary>
/// Configuration data for a tower's permanent Meta Progression upgrade.
/// </summary>
[CreateAssetMenu(fileName = "NewTowerMetaUpgrade", menuName = "Tower Defense/Tower Meta Upgrade")]
public class TowerMetaUpgradeSO : ScriptableObject
{
    #region Variables & Properties
    [field: Header("Tower Reference")]
    [field: SerializeField] public TowerSO BaseTowerData { get; private set; }

    [field: Header("Upgrade Scaling")]
    [field: SerializeField] public float DamageBonusPercentPerLevel { get; private set; } = DefaultDamageBonusPercent;
    [field: SerializeField] public int BaseGemCost { get; private set; } = DefaultBaseGemCost;
    [field: SerializeField] public float GemCostMultiplier { get; private set; } = DefaultGemCostMultiplier;
    [field: SerializeField] public int MaxLevel { get; private set; } = DefaultMaxLevel;

    public string TowerId => BaseTowerData != null ? BaseTowerData.name : string.Empty;

    private const float DefaultDamageBonusPercent = 10f;
    private const int DefaultBaseGemCost = 10;
    private const float DefaultGemCostMultiplier = 1.5f;
    private const int DefaultMaxLevel = 10;
    private const int MinLevel = 0;
    private const int MinCost = 1;
    private const float ZeroBonus = 0f;
    #endregion

    #region Public Methods
    /// <summary>
    /// Returns the Gem cost required to upgrade from currentLevel to the next level.
    /// </summary>
    public int GetUpgradeCost(int currentLevel)
    {
        int clampedLevel = Mathf.Max(MinLevel, currentLevel);
        float scaledCost = BaseGemCost * Mathf.Pow(GemCostMultiplier, clampedLevel);
        return Mathf.Max(MinCost, Mathf.RoundToInt(scaledCost));
    }

    /// <summary>
    /// Returns total bonus damage percentage granted at the given meta level.
    /// </summary>
    public float GetDamageBonusPercent(int level)
    {
        if (level <= MinLevel) return ZeroBonus;

        int clampedLevel = Mathf.Clamp(level, MinLevel, MaxLevel);
        return clampedLevel * DamageBonusPercentPerLevel;
    }

    public bool IsMaxLevel(int currentLevel)
    {
        return currentLevel >= MaxLevel;
    }
    #endregion
}

