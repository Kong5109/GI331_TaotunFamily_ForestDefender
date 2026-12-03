using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TimedEnemyEntry
{
    [field: SerializeField] public GameObject Prefab { get; set; }
    [field: SerializeField] [field: Min(0f)] public float UnlockAfterSeconds { get; set; }
}

public class EnemySpawner : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Timing Settings")]
    [field: SerializeField] public float WarmupDuration { get; private set; } = DefaultWarmupDuration;
    [field: SerializeField] public float MaxSurvivalTime { get; private set; } = DefaultMaxSurvivalTime;
    [field: SerializeField] public float SpawnInterval { get; private set; } = DefaultTrickleInterval;

    [field: Header("Wave Cycle Settings (Hero & Castle Style)")]
    [field: SerializeField] public bool RestrictToSingleEnemyType { get; private set; } = true;
    [field: SerializeField] [field: Min(0)] public int PrimaryEnemyIndex { get; private set; } = FirstIndex;
    [field: SerializeField] [field: Min(0f)] public float TrickleDuration { get; private set; } = DefaultTrickleDuration;
    [field: SerializeField] [field: Min(0.1f)] public float TrickleSpawnInterval { get; private set; } = DefaultTrickleInterval;
    [field: SerializeField] [field: Min(1)] public int TrickleBurstCount { get; private set; } = DefaultTrickleBurstCount;
    [field: SerializeField] [field: Min(0f)] public float SurgeDuration { get; private set; } = DefaultSurgeDuration;
    [field: SerializeField] [field: Min(0.1f)] public float SurgeSpawnInterval { get; private set; } = DefaultSurgeInterval;
    [field: SerializeField] [field: Min(1)] public int SurgeBurstCount { get; private set; } = DefaultSurgeBurstCount;
    [field: SerializeField] [field: Min(0f)] public float BurstSubDelay { get; private set; } = DefaultBurstSubDelay;
    [field: SerializeField] [field: Min(0f)] public float BreatherDuration { get; private set; } = DefaultBreatherDuration;
    [field: SerializeField] [field: Range(0.5f, 1f)] public float CycleIntervalScale { get; private set; } = DefaultCycleIntervalScale;

    [field: Header("Object Pooling")]
    [field: SerializeField] public int InitialPoolSize { get; private set; } = DefaultInitialPoolSize;

    public float SurvivalTime { get; private set; }
    public int CurrentCycle { get; private set; }
    public IReadOnlyList<Enemy> EnemyRemaining => activeEnemies;
    public bool IsWarmupFinished { get; private set; }
    public bool IsSpawningCompleted { get; private set; }
    public bool IsGameWon { get; private set; }

    public event Action<float, float> OnSurvivalTimeUpdated;
    public event Action OnGameVictory;

    private const float DefaultWarmupDuration = 10f;
    private const float DefaultMaxSurvivalTime = 60f;
    private const float DefaultTrickleDuration = 12f;
    private const float DefaultTrickleInterval = 2.5f;
    private const int DefaultTrickleBurstCount = 1;
    private const float DefaultSurgeDuration = 10f;
    private const float DefaultSurgeInterval = 0.65f;
    private const int DefaultSurgeBurstCount = 2;
    private const float DefaultBurstSubDelay = 0.2f;
    private const float DefaultBreatherDuration = 4f;
    private const float DefaultCycleIntervalScale = 0.9f;
    private const float InitialCycleScale = 1f;
    private const int DefaultInitialPoolSize = 25;
    private const float MinSpawnInterval = 0.35f;
    private const int MinBurstCount = 1;
    private const int CycleIncrement = 1;
    private const float ZeroValue = 0f;
    private const float UseDefaultStat = -1f;
    private const float HalfMultiplier = 0.5f;
    private const float ZeroAngle = 0f;
    private const float ArrowHeadAngle = 25f;
    private const float ArrowHeadLength = 0.4f;
    private const float WaypointGizmoRadius = 0.2f;
    private const int MinWaypointCount = 2;
    private const int FirstIndex = 0;

    [Header("References")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private List<GameObject> enemyPrefabs = new();
    [SerializeField] private List<TimedEnemyEntry> timedEnemyEntries = new();
    [SerializeField] private List<Transform> waypoints = new();
    [SerializeField] private CoreTower coreTower;

    private readonly List<Enemy> activeEnemies = new();
    private readonly Dictionary<int, Queue<Enemy>> enemyPools = new();
    private readonly Dictionary<Enemy, int> enemyPrefabIndexMap = new();
    private readonly List<GameObject> validSpawnPrefabs = new();
    private readonly List<float> validPrefabUnlockTimes = new();
    private readonly List<int> unlockedPrefabIndicesBuffer = new();
    private Coroutine spawnLoopCoroutine;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        InitializeEnemyPool();
    }

    private void Start()
    {
        StartSpawnEnemy();
    }

    private void OnDrawGizmos()
    {
        DrawWaypointPathGizmos();
    }

    private void OnDisable()
    {
        if (spawnLoopCoroutine != null)
        {
            StopCoroutine(spawnLoopCoroutine);
            spawnLoopCoroutine = null;
        }

        for (int i = 0; i < activeEnemies.Count; i++)
        {
            if (activeEnemies[i] != null)
            {
                activeEnemies[i].OnDied -= HandleEnemyDied;
            }
        }
    }
    #endregion

    #region Public Methods
    public void StartSpawnEnemy()
    {
        if (spawnLoopCoroutine != null)
        {
            StopCoroutine(spawnLoopCoroutine);
        }

        spawnLoopCoroutine = StartCoroutine(SpawnGameRoutine());
    }

    public void StopSpawning()
    {
        if (spawnLoopCoroutine != null)
        {
            StopCoroutine(spawnLoopCoroutine);
            spawnLoopCoroutine = null;
        }
    }
    #endregion

    #region Private Methods
    private void InitializeEnemyPool()
    {
        validSpawnPrefabs.Clear();
        validPrefabUnlockTimes.Clear();
        enemyPools.Clear();
        enemyPrefabIndexMap.Clear();

        if (timedEnemyEntries != null && timedEnemyEntries.Count > 0)
        {
            for (int i = 0; i < timedEnemyEntries.Count; i++)
            {
                TimedEnemyEntry entry = timedEnemyEntries[i];
                if (entry != null && entry.Prefab != null)
                {
                    validSpawnPrefabs.Add(entry.Prefab);
                    validPrefabUnlockTimes.Add(Mathf.Max(ZeroValue, entry.UnlockAfterSeconds));
                }
            }
        }

        if (validSpawnPrefabs.Count == 0 && enemyPrefabs != null)
        {
            for (int i = 0; i < enemyPrefabs.Count; i++)
            {
                if (enemyPrefabs[i] != null)
                {
                    validSpawnPrefabs.Add(enemyPrefabs[i]);
                    validPrefabUnlockTimes.Add(ZeroValue);
                }
            }
        }

        if (validSpawnPrefabs.Count == 0 && enemyPrefab != null)
        {
            validSpawnPrefabs.Add(enemyPrefab);
            validPrefabUnlockTimes.Add(ZeroValue);
        }

        if (validSpawnPrefabs.Count == 0) return;

        for (int prefabIndex = 0; prefabIndex < validSpawnPrefabs.Count; prefabIndex++)
        {
            enemyPools[prefabIndex] = new Queue<Enemy>();
        }

        for (int i = 0; i < InitialPoolSize; i++)
        {
            int prefabIndex = i % validSpawnPrefabs.Count;
            CreateNewEnemyForPool(prefabIndex);
        }
    }

    private Enemy CreateNewEnemyForPool(int prefabIndex)
    {
        GameObject prefab = validSpawnPrefabs[prefabIndex];
        GameObject enemyObj = Instantiate(prefab, transform);
        enemyObj.SetActive(false);

        if (!enemyObj.TryGetComponent<Enemy>(out var enemy))
        {
            enemy = enemyObj.AddComponent<Enemy>();
        }

        enemyPrefabIndexMap[enemy] = prefabIndex;
        enemyPools[prefabIndex].Enqueue(enemy);
        return enemy;
    }

    private Enemy GetEnemyFromPool(int prefabIndex)
    {
        Queue<Enemy> pool = enemyPools[prefabIndex];
        if (pool.Count == 0)
        {
            CreateNewEnemyForPool(prefabIndex);
        }

        return pool.Dequeue();
    }

    private void ReturnEnemyToPool(Enemy enemy)
    {
        if (enemy == null) return;

        enemy.gameObject.SetActive(false);
        if (enemyPrefabIndexMap.TryGetValue(enemy, out int prefabIndex) && enemyPools.TryGetValue(prefabIndex, out var pool))
        {
            pool.Enqueue(enemy);
        }
    }

    private IEnumerator SpawnGameRoutine()
    {
        // 1. ช่วง Warmup ก่อนเริ่มปล่อยศัตรู
        IsWarmupFinished = false;
        yield return new WaitForSeconds(WarmupDuration);
        IsWarmupFinished = true;

        // 2. ช่วงปล่อยศัตรูแบบแบ่งจังหวะวนเป็นรอบ (Trickle -> Surge -> Breather)
        CurrentCycle = FirstIndex;
        float currentScale = InitialCycleScale;

        while (SurvivalTime < MaxSurvivalTime)
        {
            CurrentCycle += CycleIncrement;

            float trickleInterval = Mathf.Max(MinSpawnInterval, TrickleSpawnInterval * currentScale);
            yield return RunSpawnPhase(TrickleDuration, trickleInterval, TrickleBurstCount);
            if (IsSpawnLoopTerminated()) yield break;
            if (SurvivalTime >= MaxSurvivalTime) break;

            float surgeInterval = Mathf.Max(MinSpawnInterval, SurgeSpawnInterval * currentScale);
            yield return RunSpawnPhase(SurgeDuration, surgeInterval, SurgeBurstCount);
            if (IsSpawnLoopTerminated()) yield break;
            if (SurvivalTime >= MaxSurvivalTime) break;

            yield return RunBreatherPhase(BreatherDuration);
            if (IsSpawnLoopTerminated()) yield break;

            currentScale *= CycleIntervalScale;
        }

        IsSpawningCompleted = true;

        // 3. เมื่อเวลาหมด รอจนกว่าศัตรูตัวสุดท้ายในฉากจะถูกกำจัดหมด
        while (activeEnemies.Count > 0)
        {
            yield return null;
        }

        HandleVictory();
    }

    private IEnumerator RunSpawnPhase(float phaseDuration, float spawnInterval, int burstCount)
    {
        if (phaseDuration <= ZeroValue) yield break;

        float phaseElapsed = ZeroValue;
        float spawnTimer = ZeroValue;

        while (phaseElapsed < phaseDuration && SurvivalTime < MaxSurvivalTime)
        {
            if (IsSpawnLoopTerminated()) yield break;

            if (spawnTimer <= ZeroValue)
            {
                yield return SpawnBurstRoutine(burstCount);
                if (IsSpawnLoopTerminated() || SurvivalTime >= MaxSurvivalTime) yield break;
                spawnTimer = spawnInterval;
            }

            float delta = Time.deltaTime;
            phaseElapsed += delta;
            spawnTimer -= delta;
            AdvanceSurvivalTime(delta);

            yield return null;
        }
    }

    private IEnumerator RunBreatherPhase(float breatherDuration)
    {
        if (breatherDuration <= ZeroValue) yield break;

        float elapsed = ZeroValue;
        while (elapsed < breatherDuration && SurvivalTime < MaxSurvivalTime)
        {
            if (IsSpawnLoopTerminated()) yield break;

            float delta = Time.deltaTime;
            elapsed += delta;
            AdvanceSurvivalTime(delta);

            yield return null;
        }
    }

    private IEnumerator SpawnBurstRoutine(int burstCount)
    {
        int safeCount = Mathf.Max(MinBurstCount, burstCount);
        for (int i = 0; i < safeCount; i++)
        {
            if (IsSpawnLoopTerminated() || SurvivalTime >= MaxSurvivalTime) yield break;

            SpawnSingleEnemy();

            if (i < safeCount - CycleIncrement && BurstSubDelay > ZeroValue)
            {
                float subElapsed = ZeroValue;
                while (subElapsed < BurstSubDelay && SurvivalTime < MaxSurvivalTime)
                {
                    if (IsSpawnLoopTerminated()) yield break;

                    float delta = Time.deltaTime;
                    subElapsed += delta;
                    AdvanceSurvivalTime(delta);
                    yield return null;
                }
            }
        }
    }

    private void AdvanceSurvivalTime(float delta)
    {
        SurvivalTime = Mathf.Min(MaxSurvivalTime, SurvivalTime + delta);
        OnSurvivalTimeUpdated?.Invoke(SurvivalTime, MaxSurvivalTime);
    }

    private bool IsSpawnLoopTerminated()
    {
        if (coreTower != null && coreTower.IsDestroyed)
        {
            spawnLoopCoroutine = null;
            return true;
        }

        return false;
    }

    private void SpawnSingleEnemy()
    {
        if (validSpawnPrefabs.Count == 0 || waypoints == null || waypoints.Count < MinWaypointCount) return;

        int prefabIndex = SelectEnemyPrefabIndex();

        Enemy enemy = GetEnemyFromPool(prefabIndex);
        activeEnemies.Add(enemy);
        enemy.OnDied += HandleEnemyDied;

        enemy.Initialize(waypoints, ZeroValue, UseDefaultStat, ZeroValue, 0);
    }

    private int SelectEnemyPrefabIndex()
    {
        if (timedEnemyEntries != null && timedEnemyEntries.Count > 0)
        {
            unlockedPrefabIndicesBuffer.Clear();
            for (int i = 0; i < validPrefabUnlockTimes.Count; i++)
            {
                if (SurvivalTime >= validPrefabUnlockTimes[i])
                {
                    unlockedPrefabIndicesBuffer.Add(i);
                }
            }

            if (unlockedPrefabIndicesBuffer.Count == 0)
            {
                return FirstIndex;
            }

            int pick = UnityEngine.Random.Range(FirstIndex, unlockedPrefabIndicesBuffer.Count);
            return unlockedPrefabIndicesBuffer[pick];
        }

        return RestrictToSingleEnemyType
            ? Mathf.Clamp(PrimaryEnemyIndex, FirstIndex, validSpawnPrefabs.Count - CycleIncrement)
            : UnityEngine.Random.Range(FirstIndex, validSpawnPrefabs.Count);
    }

    private void HandleEnemyDied(Enemy enemy)
    {
        if (enemy == null) return;

        enemy.OnDied -= HandleEnemyDied;
        activeEnemies.Remove(enemy);
        ReturnEnemyToPool(enemy);
    }

    private void HandleVictory()
    {
        if (IsGameWon) return;

        IsGameWon = true;
        Debug.Log("Victory! All enemies cleared after time expired.");
        OnGameVictory?.Invoke();
    }

    private void DrawWaypointPathGizmos()
    {
        if (waypoints == null || waypoints.Count < MinWaypointCount) return;

        for (int i = 0; i < waypoints.Count; i++)
        {
            Transform currentPoint = waypoints[i];
            if (currentPoint == null) continue;

            // ไฮไลต์จุดเกิด (จุดแรก) และจุดปลายทาง (จุดสุดท้าย)
            if (i == FirstIndex)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(currentPoint.position, WaypointGizmoRadius);
            }
            else if (i == waypoints.Count - 1)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(currentPoint.position, WaypointGizmoRadius);
            }
            else
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(currentPoint.position, WaypointGizmoRadius);
            }

            // วาดเส้นและหัวลูกศรชี้ไปยัง Waypoint ถัดไป
            if (i < waypoints.Count - 1)
            {
                Transform nextPoint = waypoints[i + 1];
                if (nextPoint == null) continue;

                Vector3 startPos = currentPoint.position;
                Vector3 endPos = nextPoint.position;

                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(startPos, endPos);

                DrawArrowHead(startPos, endPos);
            }
        }
    }

    private void DrawArrowHead(Vector3 start, Vector3 end)
    {
        Vector3 direction = (end - start).normalized;
        if (direction == Vector3.zero) return;

        Vector3 midPoint = (start + end) * HalfMultiplier;
        Vector3 right = Quaternion.Euler(ZeroAngle, ZeroAngle, ArrowHeadAngle) * -direction;
        Vector3 left = Quaternion.Euler(ZeroAngle, ZeroAngle, -ArrowHeadAngle) * -direction;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(midPoint, midPoint + right * ArrowHeadLength);
        Gizmos.DrawLine(midPoint, midPoint + left * ArrowHeadLength);
    }
    #endregion
}

