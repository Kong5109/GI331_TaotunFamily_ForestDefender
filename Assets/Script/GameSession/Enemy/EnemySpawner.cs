using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Timing Settings")]
    [field: SerializeField] public float WarmupDuration { get; private set; } = 10f;
    [field: SerializeField] public float MaxSurvivalTime { get; private set; } = 60f;
    [field: SerializeField] public float SpawnInterval { get; private set; } = 2f;

    [field: Header("Object Pooling")]
    [field: SerializeField] public int InitialPoolSize { get; private set; } = 15;

    public float SurvivalTime { get; private set; }
    public IReadOnlyList<Enemy> EnemyRemaining => activeEnemies;
    public bool IsWarmupFinished { get; private set; }
    public bool IsSpawningCompleted { get; private set; }
    public bool IsGameWon { get; private set; }

    public event Action<float, float> OnSurvivalTimeUpdated;
    public event Action OnGameVictory;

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
    [SerializeField] private List<Transform> waypoints = new();
    [SerializeField] private CoreTower coreTower;

    private readonly List<Enemy> activeEnemies = new();
    private readonly Dictionary<int, Queue<Enemy>> enemyPools = new();
    private readonly Dictionary<Enemy, int> enemyPrefabIndexMap = new();
    private readonly List<GameObject> validSpawnPrefabs = new();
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
        enemyPools.Clear();
        enemyPrefabIndexMap.Clear();

        if (enemyPrefabs != null)
        {
            for (int i = 0; i < enemyPrefabs.Count; i++)
            {
                if (enemyPrefabs[i] != null)
                {
                    validSpawnPrefabs.Add(enemyPrefabs[i]);
                }
            }
        }

        if (validSpawnPrefabs.Count == 0 && enemyPrefab != null)
        {
            validSpawnPrefabs.Add(enemyPrefab);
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

        // 2. ช่วงปล่อยศัตรูต่อเนื่องทุก ๆ SpawnInterval จนกว่าเวลาจะหมด
        WaitForSeconds intervalWait = new WaitForSeconds(SpawnInterval);

        while (SurvivalTime < MaxSurvivalTime)
        {
            if (coreTower != null && coreTower.IsDestroyed)
            {
                spawnLoopCoroutine = null;
                yield break;
            }

            SpawnSingleEnemy();

            yield return intervalWait;

            SurvivalTime = Mathf.Min(MaxSurvivalTime, SurvivalTime + SpawnInterval);
            OnSurvivalTimeUpdated?.Invoke(SurvivalTime, MaxSurvivalTime);
        }

        IsSpawningCompleted = true;

        // 3. เมื่อเวลาหมด รอจนกว่าศัตรูตัวสุดท้ายในฉากจะถูกกำจัดหมด
        while (activeEnemies.Count > 0)
        {
            yield return null;
        }

        HandleVictory();
    }

    private void SpawnSingleEnemy()
    {
        if (validSpawnPrefabs.Count == 0 || waypoints == null || waypoints.Count < MinWaypointCount) return;

        int prefabIndex = UnityEngine.Random.Range(FirstIndex, validSpawnPrefabs.Count);
        Enemy enemy = GetEnemyFromPool(prefabIndex);
        activeEnemies.Add(enemy);
        enemy.OnDied += HandleEnemyDied;

        enemy.Initialize(waypoints, ZeroValue, UseDefaultStat, ZeroValue, 0);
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

