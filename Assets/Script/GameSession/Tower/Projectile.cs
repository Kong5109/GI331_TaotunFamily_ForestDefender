using System;
using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Movement & Lifetime")]
    [field: SerializeField] public float Speed { get; private set; } = 10f;
    [field: SerializeField] public float MaxLifetime { get; private set; } = 4f;

    public float Damage { get; private set; }
    public bool IsPierce { get; private set; }
    public bool IsCrit { get; private set; }
    public float CritMultiplier { get; private set; }
    public Vector2 Direction { get; private set; }

    private const float ZeroValue = 0f;
    private const float ZeroAngle = 0f;

    private readonly HashSet<Enemy> hitEnemies = new();
    private Action<Projectile> onDespawnCallback;
    private float currentLifetime;
    private bool isInitialized;
    #endregion

    #region Unity Lifecycle Methods
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isInitialized) return;

        if (other.TryGetComponent<Enemy>(out var enemy))
        {
            if (!enemy.IsDead && hitEnemies.Add(enemy))
            {
                OnEnemyHit(enemy);
            }
        }
    }

    private void Update()
    {
        if (!isInitialized) return;

        Move();
        CheckLifetime();
    }
    #endregion

    #region Public Methods
    public void Initialize(
        float damage,
        float speed,
        bool isPierce,
        bool isCrit,
        float critMultiplier,
        Vector2 direction,
        Action<Projectile> returnToPoolCallback)
    {
        Damage = damage;
        Speed = speed > ZeroValue ? speed : Speed;
        IsPierce = isPierce;
        IsCrit = isCrit;
        CritMultiplier = critMultiplier;
        onDespawnCallback = returnToPoolCallback;

        hitEnemies.Clear();
        currentLifetime = ZeroValue;
        isInitialized = true;

        SetDirection(direction);
        OnInitialize();
        gameObject.SetActive(true);
    }

    public void DoDamage(Enemy enemy)
    {
        if (enemy == null || enemy.IsDead) return;

        enemy.TakeDamage(Damage, IsCrit, CritMultiplier);
    }

    public void Despawn()
    {
        if (!isInitialized) return;

        isInitialized = false;
        gameObject.SetActive(false);
        onDespawnCallback?.Invoke(this);
    }
    #endregion

    #region Protected Methods
    protected virtual void OnInitialize()
    {
    }

    protected virtual void OnEnemyHit(Enemy enemy)
    {
        DoDamage(enemy);

        if (!IsPierce)
        {
            Despawn();
        }
    }

    protected bool HasHitEnemy(Enemy enemy)
    {
        return enemy != null && hitEnemies.Contains(enemy);
    }

    protected void SetDirection(Vector2 newDirection)
    {
        if (newDirection == Vector2.zero) return;

        Direction = newDirection.normalized;
        RotateTowardsDirection(Direction);
    }
    #endregion

    #region Private Methods
    private void Move()
    {
        transform.position += (Vector3)(Direction * (Speed * Time.deltaTime));
    }

    private void CheckLifetime()
    {
        currentLifetime += Time.deltaTime;
        if (currentLifetime >= MaxLifetime)
        {
            Despawn();
        }
    }

    private void RotateTowardsDirection(Vector2 direction)
    {
        if (direction == Vector2.zero) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(ZeroAngle, ZeroAngle, angle);
    }
    #endregion
}
