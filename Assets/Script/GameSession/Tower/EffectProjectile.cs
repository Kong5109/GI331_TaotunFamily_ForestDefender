using UnityEngine;

/// <summary>
/// Projectile variant that attaches an EnemyStatusEffect component to the hit enemy via AddComponent.
/// </summary>
public class EffectProjectile : Projectile
{
    #region Variables & Properties
    [field: Header("Effect Settings")]
    [field: SerializeField] public float EffectDuration { get; private set; } = DefaultEffectDuration;

    private const float DefaultEffectDuration = 3f;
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

            statusEffect.ApplyEffect(EffectDuration);
        }

        if (!IsPierce)
        {
            Despawn();
        }
    }
    #endregion
}

