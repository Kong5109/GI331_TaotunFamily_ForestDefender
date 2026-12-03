using System;
using System.Collections.Generic;
using UnityEngine;

public enum TowerState
{
    Idle,
    Targeting,
    Attack
}

public class TowerSystem : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Tower Configuration")]
    [field: SerializeField] public TowerSO StatData { get; private set; }
    [field: SerializeField] public TowerMetaUpgradeSO MetaUpgradeData { get; private set; }
    [field: SerializeField] public Transform FirePoint { get; private set; }
    [field: SerializeField] public GameObject ProjectilePrefab { get; private set; }
    [field: SerializeField] public LayerMask EnemyLayer { get; private set; }
    [field: SerializeField] public bool IsPierce { get; private set; }
    [field: SerializeField] public float ProjectileSpeed { get; private set; } = 12f;
    [field: SerializeField] public int InitialPoolSize { get; private set; } = 10;

    [field: Header("Burst Fire Settings")]
    [field: SerializeField] [field: Min(1)] public int ShotsPerAttack { get; private set; } = DefaultShotsPerAttack;
    [field: SerializeField] [field: Min(0f)] public float BurstShotDelay { get; private set; } = DefaultBurstShotDelay;

    [field: Header("Runtime Stats & Level")]
    [field: SerializeField] public float CurrentLevel { get; private set; } = 1f;
    public float MetaDamageBonusPercent { get; private set; }
    public float Damage { get; private set; }
    public float Range { get; private set; }
    public float Rate { get; private set; }
    public float CriRate { get; private set; }
    public float CriDmg { get; private set; }

    [field: Header("Buff Modifiers (%)")]
    public float BuffDamage { get; private set; }
    public float BuffRange { get; private set; }
    public float BuffRate { get; private set; }
    public float BuffCriRate { get; private set; }
    public float BuffCriDmg { get; private set; }

    public TowerState CurrentState { get; private set; } = TowerState.Idle;
    public Enemy CurrentTarget { get; private set; }

    public event Action OnFired;

    private const float ZeroValue = 0f;
    private const float PercentDivisor = 100f;
    private const float PercentBase = 1f;
    private const float MinRateThreshold = 0.05f;
    private const float MinRangeThreshold = 0.1f;
    private const float MinPercentThreshold = 0f;
    private const float MaxPercentThreshold = 100f;
    private const int DefaultShotsPerAttack = 1;
    private const int SingleShotDecrement = 1;
    private const int NoPendingShots = 0;
    private const float DefaultBurstShotDelay = 0.1f;
    private const int HitBufferSize = 32;

    private readonly Collider2D[] hitBuffer = new Collider2D[HitBufferSize];
    private readonly Queue<Projectile> projectilePool = new();
    private ContactFilter2D contactFilter;
    private float attackCooldownTimer;
    private int pendingBurstShots;
    private float burstTimer;
    private Vector2 lastFireDirection = Vector2.right;
    private bool isBuffSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        InitializeContactFilter();
        InitializeProjectilePool();
        UpdateStats();
    }

    private void OnEnable()
    {
        SubscribeToSessionBuffs();
        ApplyBuffsFromSession();
    }

    private void Start()
    {
        if (FirePoint == null)
        {
            FirePoint = transform;
        }

        SubscribeToSessionBuffs();
        ApplyBuffsFromSession();
    }

    private void Update()
    {
        HandleCooldownTimer();
        HandleStateMachine();
        HandleBurstFire();
    }

    private void OnDisable()
    {
        UnsubscribeFromSessionBuffs();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        float displayRange = Range > ZeroValue ? Range : (StatData != null ? StatData.Range : ZeroValue);
        Gizmos.DrawWireSphere(transform.position, displayRange);
    }
    #endregion

    #region Public Methods
    public void Initialize(TowerSO statData, float initialLevel)
    {
        StatData = statData;
        CurrentLevel = initialLevel;
        UpdateStats();
    }

    public void SetLevel(float newLevel)
    {
        CurrentLevel = newLevel;
        UpdateStats();
    }

    public void UpdateBuffs(float buffDmg, float buffRange, float buffRate, float buffCriRate, float buffCriDmg)
    {
        BuffDamage = buffDmg;
        BuffRange = buffRange;
        BuffRate = buffRate;
        BuffCriRate = buffCriRate;
        BuffCriDmg = buffCriDmg;

        UpdateStats();
    }

    public void UpdateStats()
    {
        if (StatData == null) return;

        MetaDamageBonusPercent = ResolveMetaDamageBonusPercent();
        float baseDamageWithMeta = StatData.BaseDamage * (PercentBase + (MetaDamageBonusPercent / PercentDivisor));
        Damage = baseDamageWithMeta * (PercentBase + (BuffDamage / PercentDivisor));

        Range = Mathf.Max(MinRangeThreshold, StatData.Range * (PercentBase + (BuffRange / PercentDivisor)));
        Rate = Mathf.Max(MinRateThreshold, StatData.Rate * (PercentBase + (BuffRate / PercentDivisor)));

        CriRate = Mathf.Clamp(StatData.CriRate * (PercentBase + (BuffCriRate / PercentDivisor)), MinPercentThreshold, MaxPercentThreshold);
        CriDmg = StatData.CriDmg * (PercentBase + (BuffCriDmg / PercentDivisor));
    }

    public Enemy FindEnemy()
    {
        int hitCount = Physics2D.OverlapCircle(transform.position, Range, contactFilter, hitBuffer);
        if (hitCount == 0) return null;

        Enemy closestEnemy = null;
        float shortestDistance = float.MaxValue;
        Vector2 currentPosition = transform.position;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D collider = hitBuffer[i];
            if (collider == null) continue;

            if (collider.TryGetComponent<Enemy>(out var enemy))
            {
                if (enemy.IsDead) continue;

                float distance = Vector2.Distance(currentPosition, enemy.transform.position);
                if (distance < shortestDistance)
                {
                    shortestDistance = distance;
                    closestEnemy = enemy;
                }
            }
        }

        return closestEnemy;
    }

    public void Idle()
    {
        CurrentState = TowerState.Idle;
        CurrentTarget = null;
    }

    public void Attack()
    {
        if (CurrentTarget == null || CurrentTarget.IsDead) return;

        CurrentState = TowerState.Attack;
        FireSingleShot(CurrentTarget);

        int totalShots = Mathf.Max(DefaultShotsPerAttack, ShotsPerAttack);
        pendingBurstShots = totalShots - SingleShotDecrement;
        burstTimer = BurstShotDelay;

        attackCooldownTimer = Rate > ZeroValue ? (PercentBase / Rate) : PercentBase;
    }
    #endregion

    #region Private Methods
    private void FireSingleShot(Enemy target)
    {
        Vector2 direction = target != null && !target.IsDead
            ? ((Vector2)target.transform.position - (Vector2)FirePoint.position).normalized
            : lastFireDirection;

        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        lastFireDirection = direction;
        bool isCrit = UnityEngine.Random.Range(MinPercentThreshold, MaxPercentThreshold) <= CriRate;

        Projectile projectile = GetProjectileFromPool();
        if (projectile != null)
        {
            projectile.transform.position = FirePoint.position;
            projectile.Initialize(
                Damage,
                ProjectileSpeed,
                IsPierce,
                isCrit,
                CriDmg,
                direction,
                ReturnProjectileToPool
            );
        }

        OnFired?.Invoke();
    }

    private void HandleBurstFire()
    {
        if (pendingBurstShots <= NoPendingShots) return;

        burstTimer -= Time.deltaTime;
        if (burstTimer > ZeroValue) return;

        Enemy burstTarget = (CurrentTarget != null && !CurrentTarget.IsDead) ? CurrentTarget : FindEnemy();
        FireSingleShot(burstTarget);

        pendingBurstShots -= SingleShotDecrement;
        burstTimer = BurstShotDelay;
    }
    private void HandleCooldownTimer()
    {
        if (attackCooldownTimer > ZeroValue)
        {
            attackCooldownTimer -= Time.deltaTime;
        }
    }

    private void HandleStateMachine()
    {
        CurrentTarget = FindEnemy();

        if (CurrentTarget == null)
        {
            Idle();
            return;
        }

        CurrentState = TowerState.Targeting;

        if (attackCooldownTimer <= ZeroValue)
        {
            Attack();
        }
    }

    private void SubscribeToSessionBuffs()
    {
        if (isBuffSubscribed || GameSession.Instance == null) return;

        GameSession.Instance.OnBuffStatsChanged += HandleGlobalBuffUpdated;
        isBuffSubscribed = true;
    }

    private void UnsubscribeFromSessionBuffs()
    {
        if (!isBuffSubscribed) return;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnBuffStatsChanged -= HandleGlobalBuffUpdated;
        }

        isBuffSubscribed = false;
    }

    private void HandleGlobalBuffUpdated()
    {
        ApplyBuffsFromSession();
    }

    private void ApplyBuffsFromSession()
    {
        GameSession session = GameSession.Instance;
        if (session == null) return;

        UpdateBuffs(
            session.BuffDamage,
            session.BuffRange,
            session.BuffRate,
            session.BuffCriRate,
            session.BuffCriDmg);
    }

    private float ResolveMetaDamageBonusPercent()
    {
        if (PlayerSaveDataController.HasInstance)
        {
            PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
            int metaLevel = saveController.GetTowerLevel(StatData);
            CurrentLevel = metaLevel;

            return MetaUpgradeData != null
                ? MetaUpgradeData.GetDamageBonusPercent(metaLevel)
                : saveController.GetTowerDamageBonusPercent(StatData);
        }

        if (MetaUpgradeData != null)
        {
            return MetaUpgradeData.GetDamageBonusPercent(Mathf.RoundToInt(CurrentLevel));
        }

        return ZeroValue;
    }

    private void InitializeContactFilter()
    {
        contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(EnemyLayer);
        contactFilter.useLayerMask = true;
        contactFilter.useTriggers = true;
    }

    private void InitializeProjectilePool()
    {
        if (ProjectilePrefab == null) return;

        for (int i = 0; i < InitialPoolSize; i++)
        {
            CreateNewProjectileForPool();
        }
    }

    private Projectile CreateNewProjectileForPool()
    {
        if (ProjectilePrefab == null) return null;

        GameObject projectileObj = Instantiate(ProjectilePrefab, transform);
        projectileObj.SetActive(false);

        if (!projectileObj.TryGetComponent<Projectile>(out var projectile))
        {
            projectile = projectileObj.AddComponent<Projectile>();
        }

        projectilePool.Enqueue(projectile);
        return projectile;
    }

    private Projectile GetProjectileFromPool()
    {
        if (projectilePool.Count == 0)
        {
            CreateNewProjectileForPool();
        }

        return projectilePool.Count > 0 ? projectilePool.Dequeue() : null;
    }

    private void ReturnProjectileToPool(Projectile projectile)
    {
        if (projectile == null) return;

        projectile.gameObject.SetActive(false);
        projectilePool.Enqueue(projectile);
    }
    #endregion
}
