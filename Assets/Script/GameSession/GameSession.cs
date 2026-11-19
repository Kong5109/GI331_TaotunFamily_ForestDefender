using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the active run's economy state, including passive gold generation and spending.
/// </summary>
public class GameSession : MonoBehaviour
{
    #region Variables & Properties
    public static GameSession Instance { get; private set; }

    [field: Header("End-Game References")]
    [field: SerializeField] public EnemySpawner Spawner { get; private set; }
    [field: SerializeField] public CoreTower Core { get; private set; }
    [field: SerializeField] public GameReward RewardSystem { get; private set; }
    [field: SerializeField] public float VictoryDelaySeconds { get; private set; } = DefaultVictoryDelaySeconds;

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

    public bool IsGameEnded { get; private set; }
    public bool IsVictory { get; private set; }

    public event Action<int> OnGoldChanged;
    public event Action OnBuffStatsChanged;
    public event Action OnGameVictory;
    public event Action OnGameDefeat;

    private const float GoldTickIntervalSeconds = 1f;
    private const float DefaultVictoryDelaySeconds = 3f;
    private const float NormalTimeScale = 1f;
    private const float PausedTimeScale = 0f;
    private const int MinGoldAmount = 0;
    private const float MinBuffValue = 0f;
    private const int DefaultStartingGold = 0;
    private const int DefaultGoldPerSec = 1;

    private float _goldTimer;
    private bool _isVictoryPending;
    private Coroutine _victoryDelayCoroutine;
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
        Time.timeScale = NormalTimeScale;
        CurrentGold = Mathf.Max(MinGoldAmount, StartingGold);
    }

    private void OnEnable()
    {
        if (Spawner != null)
        {
            Spawner.OnGameVictory += HandleSpawnerVictory;
        }

        if (Core != null)
        {
            Core.OnCoreDestroyed += HandleCoreDestroyed;
        }
    }

    private void Update()
    {
        if (IsGameEnded) return;

        int currentGoldPerSec = TotalGoldPerSec;
        if (currentGoldPerSec <= MinGoldAmount) return;

        _goldTimer += Time.deltaTime;
        if (_goldTimer >= GoldTickIntervalSeconds)
        {
            _goldTimer -= GoldTickIntervalSeconds;
            AddGold(currentGoldPerSec);
        }
    }

    private void OnDisable()
    {
        if (Spawner != null)
        {
            Spawner.OnGameVictory -= HandleSpawnerVictory;
        }

        if (Core != null)
        {
            Core.OnCoreDestroyed -= HandleCoreDestroyed;
        }
    }

    private void OnDestroy()
    {
        if (_victoryDelayCoroutine != null)
        {
            StopCoroutine(_victoryDelayCoroutine);
            _victoryDelayCoroutine = null;
        }

        if (Instance == this)
        {
            Time.timeScale = NormalTimeScale;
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
    private void HandleSpawnerVictory()
    {
        if (IsGameEnded || _isVictoryPending) return;

        _isVictoryPending = true;
        _victoryDelayCoroutine = StartCoroutine(VictoryDelayRoutine());
    }

    private IEnumerator VictoryDelayRoutine()
    {
        if (VictoryDelaySeconds > MinBuffValue)
        {
            yield return new WaitForSeconds(VictoryDelaySeconds);
        }

        _victoryDelayCoroutine = null;
        CompleteEndGame(true);

        if (RewardSystem != null)
        {
            RewardSystem.GrantVictoryReward();
        }
    }

    private void HandleCoreDestroyed()
    {
        if (IsGameEnded || _isVictoryPending) return;

        if (Spawner != null)
        {
            Spawner.StopSpawning();
        }

        CompleteEndGame(false);

        if (RewardSystem != null)
        {
            RewardSystem.GrantDefeatReward();
        }
    }

    private void CompleteEndGame(bool isVictory)
    {
        if (IsGameEnded) return;

        IsGameEnded = true;
        IsVictory = isVictory;
        Time.timeScale = PausedTimeScale;

        if (isVictory)
        {
            OnGameVictory?.Invoke();
        }
        else
        {
            OnGameDefeat?.Invoke();
        }
    }
    #endregion
}
