using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the active run's economy state, including passive gold generation and spending.
/// </summary>
public class GameSession : MonoBehaviour
{
    #region Variables & Properties
    public static GameSession Instance { get; private set; }

    [field: Header("Economy Settings")]
    [field: SerializeField] public int StartingGold { get; private set; } = DefaultStartingGold;
    [field: SerializeField] public int GoldPerSec { get; private set; } = DefaultGoldPerSec;

    [field: SerializeField] public int CurrentGold { get; private set; }
    public int TotalGoldPerSec => Mathf.Max(MinGoldAmount, GoldPerSec + BuffGoldPerSec);

    public float BuffDamage { get; private set; }
    public float BuffRange { get; private set; }
    public float BuffRate { get; private set; }
    public float BuffCriRate { get; private set; }
    public float BuffCriDmg { get; private set; }
    public int BuffGoldPerSec { get; private set; }

    public event Action<int> OnGoldChanged;
    public event Action OnBuffStatsChanged;

    private const float GoldTickIntervalSeconds = 1f;
    private const int MinGoldAmount = 0;
    private const float MinBuffValue = 0f;
    private const int DefaultStartingGold = 0;
    private const int DefaultGoldPerSec = 1;

    private float _goldTimer;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CurrentGold = Mathf.Max(MinGoldAmount, StartingGold);
    }

    private void Update()
    {
        int currentGoldPerSec = TotalGoldPerSec;
        if (currentGoldPerSec <= MinGoldAmount) return;

        _goldTimer += Time.deltaTime;
        if (_goldTimer >= GoldTickIntervalSeconds)
        {
            _goldTimer -= GoldTickIntervalSeconds;
            AddGold(currentGoldPerSec);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Recalculates active global buff totals from all non-empty purchased buff inventory slots.
    /// </summary>
    /// <param name="inventories">The list of buff inventory slots to aggregate.</param>
    public void UpdateBuffStats(IReadOnlyList<BuffInventory> inventories)
    {
        BuffDamage = MinBuffValue;
        BuffRange = MinBuffValue;
        BuffRate = MinBuffValue;
        BuffCriRate = MinBuffValue;
        BuffCriDmg = MinBuffValue;
        BuffGoldPerSec = MinGoldAmount;

        if (inventories != null)
        {
            for (int i = 0; i < inventories.Count; i++)
            {
                BuffInventory slot = inventories[i];
                if (slot == null || slot.IsEmpty) continue;

                BuffSO buff = slot.BuffData;
                BuffDamage += buff.Damage;
                BuffRange += buff.Range;
                BuffRate += buff.Rate;
                BuffCriRate += buff.CriRate;
                BuffCriDmg += buff.CriDmg;
                BuffGoldPerSec += buff.GoldPerSec;
            }
        }

        OnBuffStatsChanged?.Invoke();
    }
    /// <summary>
    /// Adds the specified positive gold amount to the current session balance.
    /// </summary>
    /// <param name="amount">The amount of gold to add.</param>
    public void AddGold(int amount)
    {
        if (amount <= MinGoldAmount) return;

        CurrentGold += amount;
        OnGoldChanged?.Invoke(CurrentGold);
    }

    /// <summary>
    /// Attempts to deduct the specified gold amount if sufficient funds are available.
    /// </summary>
    /// <param name="amount">The amount of gold to spend.</param>
    /// <returns>True if the gold was successfully spent; otherwise, false.</returns>
    public bool TrySpendGold(int amount)
    {
        if (amount <= MinGoldAmount || CurrentGold < amount) return false;

        CurrentGold -= amount;
        OnGoldChanged?.Invoke(CurrentGold);
        return true;
    }
    #endregion

    #region Private Methods
    #endregion
}
