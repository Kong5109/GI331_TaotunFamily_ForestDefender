using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Calculates and grants Gem rewards to PlayerSaveDataController upon Victory or Defeat.
/// </summary>
public class GameReward : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Scene References")]
    [field: SerializeField] public CoreTower TargetCoreTower { get; private set; }
    [field: SerializeField] public EnemySpawner TargetEnemySpawner { get; private set; }

    [field: Header("End-Game UI")]
    [field: SerializeField] public GameObject VictoryUI { get; private set; }
    [field: SerializeField] public TextMeshProUGUI VictoryGemText { get; private set; }
    [field: SerializeField] public GameObject DefeatUI { get; private set; }
    [field: SerializeField] public TextMeshProUGUI DefeatGemText { get; private set; }
    [field: SerializeField] public string GemTextFormat { get; private set; } = DefaultGemTextFormat;

    [field: Header("Victory Reward Settings")]
    [field: SerializeField] public int VictoryBaseGem { get; private set; } = DefaultVictoryBaseGem;
    [field: SerializeField] public int PerfectCoreBonusGem { get; private set; } = DefaultPerfectCoreBonusGem;
    [field: SerializeField] public int GoodCoreBonusGem { get; private set; } = DefaultGoodCoreBonusGem;
    [field: SerializeField] public int OkCoreBonusGem { get; private set; } = DefaultOkCoreBonusGem;

    [field: Header("Defeat Reward Settings")]
    [field: SerializeField] public int DefeatProgressGem { get; private set; } = DefaultDefeatProgressGem;

    [field: Header("Threshold Settings (0 - 1)")]
    [field: SerializeField] public float PerfectCoreHpRatioThreshold { get; private set; } = DefaultPerfectRatio;
    [field: SerializeField] public float GoodCoreHpRatioThreshold { get; private set; } = DefaultGoodRatio;
    [field: SerializeField] public float DefeatProgressRatioThreshold { get; private set; } = DefaultDefeatProgressRatio;

    public int LastGrantedGem { get; private set; }
    public bool HasGrantedReward { get; private set; }

    public event Action<int> OnRewardGranted;

    private const string DefaultGemTextFormat = "+{0} Gem";
    private const int DefaultVictoryBaseGem = 50;
    private const int DefaultPerfectCoreBonusGem = 25;
    private const int DefaultGoodCoreBonusGem = 15;
    private const int DefaultOkCoreBonusGem = 0;
    private const int DefaultDefeatProgressGem = 10;
    private const float DefaultPerfectRatio = 1f;
    private const float DefaultGoodRatio = 0.5f;
    private const float DefaultDefeatProgressRatio = 0.5f;
    private const float MinRatio = 0f;
    private const float MaxRatio = 1f;
    private const int ZeroGem = 0;
    private const int DoubleGemMultiplier = 2;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (VictoryUI != null)
        {
            VictoryUI.SetActive(false);
        }

        if (DefeatUI != null)
        {
            DefeatUI.SetActive(false);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Grants Victory Gem reward using the assigned TargetCoreTower's remaining HP ratio.
    /// </summary>
    public int GrantVictoryReward()
    {
        float coreHpRatio = GetCoreHpRatio();
        return GrantVictoryReward(coreHpRatio);
    }

    /// <summary>
    /// Grants Victory Gem reward using an explicit Core HP ratio (0 to 1).
    /// </summary>
    public int GrantVictoryReward(float coreHpRatio)
    {
        if (HasGrantedReward) return LastGrantedGem;

        int totalGem = CalculateVictoryGem(coreHpRatio);
        return ApplyReward(totalGem, true);
    }

    /// <summary>
    /// Grants Defeat Gem reward using the assigned TargetEnemySpawner's survival progress ratio.
    /// </summary>
    public int GrantDefeatReward()
    {
        float progressRatio = GetMapProgressRatio();
        return GrantDefeatReward(progressRatio);
    }

    /// <summary>
    /// Grants Defeat Gem reward using an explicit map progress ratio (0 to 1).
    /// </summary>
    public int GrantDefeatReward(float mapProgressRatio)
    {
        if (HasGrantedReward) return LastGrantedGem;

        int totalGem = CalculateDefeatGem(mapProgressRatio);
        return ApplyReward(totalGem, false);
    }
    #endregion

    #region Private Methods
    private int CalculateVictoryGem(float coreHpRatio)
    {
        float clampedRatio = Mathf.Clamp(coreHpRatio, MinRatio, MaxRatio);
        int bonusGem = OkCoreBonusGem;

        if (clampedRatio >= PerfectCoreHpRatioThreshold)
        {
            bonusGem = PerfectCoreBonusGem;
        }
        else if (clampedRatio >= GoodCoreHpRatioThreshold)
        {
            bonusGem = GoodCoreBonusGem;
        }

        return VictoryBaseGem + bonusGem;
    }

    private int CalculateDefeatGem(float mapProgressRatio)
    {
        float clampedRatio = Mathf.Clamp(mapProgressRatio, MinRatio, MaxRatio);
        return clampedRatio >= DefeatProgressRatioThreshold ? DefeatProgressGem : ZeroGem;
    }

    private float GetCoreHpRatio()
    {
        if (TargetCoreTower == null || TargetCoreTower.MaxHP <= ZeroGem) return MinRatio;

        return (float)TargetCoreTower.CurrentHP / TargetCoreTower.MaxHP;
    }

    private float GetMapProgressRatio()
    {
        if (TargetEnemySpawner == null || TargetEnemySpawner.MaxSurvivalTime <= MinRatio) return MinRatio;

        return TargetEnemySpawner.SurvivalTime / TargetEnemySpawner.MaxSurvivalTime;
    }

    private int ApplyReward(int gemAmount, bool isVictory)
    {
        HasGrantedReward = true;
        int finalGem = PlayerSaveDataController.Instance.HasDoubleGem
            ? gemAmount * DoubleGemMultiplier
            : gemAmount;
        LastGrantedGem = Mathf.Max(ZeroGem, finalGem);

        if (LastGrantedGem > ZeroGem)
        {
            PlayerSaveDataController.Instance.AddGem(LastGrantedGem);
        }

        ShowResultUI(isVictory, LastGrantedGem);
        OnRewardGranted?.Invoke(LastGrantedGem);
        return LastGrantedGem;
    }

    private void ShowResultUI(bool isVictory, int gemAmount)
    {
        if (VictoryUI != null)
        {
            VictoryUI.SetActive(isVictory);
        }

        if (DefeatUI != null)
        {
            DefeatUI.SetActive(!isVictory);
        }

        TextMeshProUGUI targetText = isVictory ? VictoryGemText : DefeatGemText;
        if (targetText != null)
        {
            string format = string.IsNullOrEmpty(GemTextFormat) ? DefaultGemTextFormat : GemTextFormat;
            targetText.text = string.Format(format, gemAmount);
        }
    }
    #endregion
}
