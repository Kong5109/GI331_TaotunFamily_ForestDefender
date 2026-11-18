using System;
using UnityEngine;

public class CoreTower : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Tower Settings")]
    [field: SerializeField] public int MaxHP { get; private set; } = 100;

    public int CurrentHP { get; private set; }
    public bool IsDestroyed => CurrentHP <= MinHealthThreshold;

    public event Action<int, int> OnHPChanged;
    public event Action OnCoreDestroyed;

    private const int MinHealthThreshold = 0;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        CurrentHP = MaxHP;
    }
    #endregion

    #region Public Methods
    public void TakeDamage(int damageAmount)
    {
        if (IsDestroyed) return;

        CurrentHP = Mathf.Max(MinHealthThreshold, CurrentHP - damageAmount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);

        if (IsDestroyed)
        {
            HandleCoreDestroyed();
        }
    }
    #endregion

    #region Private Methods
    private void HandleCoreDestroyed()
    {
        Debug.LogWarning("Core Tower Destroyed! Defeat!");
#warning [PENDING: GameManager / MetaProgression] Handle defeat UI, grant Gem rewards, and save progression to JSON.
        OnCoreDestroyed?.Invoke();
    }
    #endregion
}

