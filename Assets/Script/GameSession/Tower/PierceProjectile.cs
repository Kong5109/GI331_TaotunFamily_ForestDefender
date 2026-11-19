using UnityEngine;

/// <summary>
/// Projectile variant that pierces through multiple enemies up to MaxPierceCount (<= 0 for infinite).
/// </summary>
public class PierceProjectile : Projectile
{
    #region Variables & Properties
    [field: Header("Pierce Settings")]
    [field: SerializeField] public int MaxPierceCount { get; private set; } = DefaultMaxPierceCount;

    private const int DefaultMaxPierceCount = 3;
    private const int InfinitePierceThreshold = 0;

    private int _currentHitCount;
    #endregion

    #region Protected Methods
    protected override void OnInitialize()
    {
        _currentHitCount = InfinitePierceThreshold;
    }

    protected override void OnEnemyHit(Enemy enemy)
    {
        DoDamage(enemy);
        _currentHitCount++;

        if (MaxPierceCount > InfinitePierceThreshold && _currentHitCount >= MaxPierceCount)
        {
            Despawn();
        }
    }
    #endregion
}

