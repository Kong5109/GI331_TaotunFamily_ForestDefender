using UnityEngine;

/// <summary>
/// Projectile variant that applies a Burn or Slow EnemyStatusEffect to the hit enemy.
/// </summary>
public class EffectProjectile : Projectile
{
    #region Variables & Properties
    [field: Header("Effect Settings")]
    [field: SerializeField] public StatusEffectType EffectType { get; private set; } = StatusEffectType.Burn;
    [field: SerializeField] public float EffectDuration { get; private set; } = DefaultEffectDuration;

    [field: Header("Burn Settings")]
    [field: SerializeField] public float BurnDamagePerTick { get; private set; } = DefaultBurnDamagePerTick;
    [field: SerializeField] public float BurnTickInterval { get; private set; } = DefaultBurnTickInterval;

    [field: Header("Slow Settings")]
    [field: SerializeField] [field: Range(0.1f, 0.9f)] public float SlowPercent { get; private set; } = DefaultSlowPercent;

    private const float DefaultEffectDuration = 3f;
    private const float DefaultBurnDamagePerTick = 5f;
    private const float DefaultBurnTickInterval = 0.5f;
    private const float DefaultSlowPercent = 0.4f;
    #endregion

    #region Protected Methods
    protected override void OnEnemyHit(Enemy enemy)
    {
        DoDamage(enemy);

        if (enemy != null && !enemy.IsDead)
        {
            if (!enemy.TryGetComponent<EnemyStatusEffect>(out var statusEffect))
            {
                statusEffect = enemy.gameObject.AddComponent<EnemyStatusEffect>();
            }

            if (EffectType == StatusEffectType.Burn)
            {
                statusEffect.ApplyBurn(EffectDuration, BurnDamagePerTick, BurnTickInterval);
            }
            else if (EffectType == StatusEffectType.Slow)
            {
                statusEffect.ApplySlow(EffectDuration, SlowPercent);
            }
        }

        if (!IsPierce)
        {
            Despawn();
        }
    }
    #endregion
}
