using UnityEngine;

/// <summary>
/// Projectile variant that spawns an ExplosionArea object upon hitting an enemy.
/// </summary>
public class ExplosiveProjectile : Projectile
{
    #region Variables & Properties
    [field: Header("Explosive Settings")]
    [field: SerializeField] public ExplosionArea ExplosionPrefab { get; private set; }
    #endregion

    #region Protected Methods
    protected override void OnEnemyHit(Enemy enemy)
    {
        if (ExplosionPrefab != null)
        {
            ExplosionArea explosion = Instantiate(ExplosionPrefab, transform.position, Quaternion.identity);
            explosion.Explode(Damage, IsCrit, CritMultiplier);
        }
        else
        {
            DoDamage(enemy);
        }

        Despawn();
    }
    #endregion
}

