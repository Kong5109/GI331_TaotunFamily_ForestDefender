using UnityEngine;

/// <summary>
/// Emits zero-GC particle bursts when towers are placed and when enemies dissolve on death.
/// </summary>
public class GameplayParticleManager : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Tower Place Burst")]
    [field: SerializeField] public int TowerPlaceBurstCount { get; private set; } = DefaultTowerPlaceBurstCount;
    [field: SerializeField] public Color TowerPlaceColor { get; private set; } = new Color(1f, 0.88f, 0.45f, 1f);

    [field: Header("Enemy Death Burst")]
    [field: SerializeField] public int EnemyDeathBurstCount { get; private set; } = DefaultEnemyDeathBurstCount;
    [field: SerializeField] public Color EnemyDeathColor { get; private set; } = new Color(1f, 0.42f, 0.18f, 1f);

    private const int DefaultTowerPlaceBurstCount = 16;
    private const int DefaultEnemyDeathBurstCount = 18;
    private const int ParticleSortingOrder = 60;
    private const float TowerPlaceLifetime = 0.40f;
    private const float TowerPlaceSize = 0.16f;
    private const float TowerPlaceSpeed = 2.4f;
    private const float EnemyDeathLifetime = 0.55f;
    private const float EnemyDeathSize = 0.14f;
    private const float EnemyDeathSpeed = 2.8f;
    private const float FullCircleRadians = Mathf.PI * 2f;
    private const float MinSpeedRatio = 0.45f;
    private const float MaxSpeedRatio = 1f;
    private const float ZeroValue = 0f;
    private const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
    private const string FallbackShaderName = "Sprites/Default";

    private ParticleSystem _towerPlaceSystem;
    private ParticleSystem _enemyDeathSystem;
    private TowerPlacement _towerPlacement;
    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        InitializeParticleSystems();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Private Methods
    private void InitializeParticleSystems()
    {
        Material sharedParticleMat = CreateParticleMaterial();

        _towerPlaceSystem = CreateBurstSystem("TowerPlaceParticles", TowerPlaceColor, TowerPlaceLifetime, TowerPlaceSize, sharedParticleMat);
        _enemyDeathSystem = CreateBurstSystem("EnemyDeathParticles", EnemyDeathColor, EnemyDeathLifetime, EnemyDeathSize, sharedParticleMat);
    }

    private Material CreateParticleMaterial()
    {
        Shader shader = Shader.Find(ParticleShaderName);
        if (shader == null)
        {
            shader = Shader.Find(FallbackShaderName);
        }

        return shader != null ? new Material(shader) : null;
    }

    private ParticleSystem CreateBurstSystem(string objName, Color startColor, float lifetime, float size, Material mat)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(transform, false);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSize = size;
        main.startColor = startColor;
        main.startSpeed = ZeroValue;
        main.maxParticles = 256;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = ParticleSortingOrder;
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
            }
        }

        return ps;
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        _towerPlacement = FindAnyObjectByType<TowerPlacement>(FindObjectsInactive.Include);
        if (_towerPlacement != null)
        {
            _towerPlacement.OnTowerPlacedAtPosition += HandleTowerPlacedAtPosition;
        }

        Enemy.OnAnyEnemyDeathStarted += HandleEnemyDeathStarted;
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (_towerPlacement != null)
        {
            _towerPlacement.OnTowerPlacedAtPosition -= HandleTowerPlacedAtPosition;
            _towerPlacement = null;
        }

        Enemy.OnAnyEnemyDeathStarted -= HandleEnemyDeathStarted;
        _isSubscribed = false;
    }

    private void HandleTowerPlacedAtPosition(Vector3 worldPos)
    {
        EmitRadialBurst(_towerPlaceSystem, worldPos, TowerPlaceBurstCount, TowerPlaceSpeed, TowerPlaceColor);
    }

    private void HandleEnemyDeathStarted(Vector3 worldPos)
    {
        EmitRadialBurst(_enemyDeathSystem, worldPos, EnemyDeathBurstCount, EnemyDeathSpeed, EnemyDeathColor);
    }

    private void EmitRadialBurst(ParticleSystem ps, Vector3 worldPos, int count, float maxSpeed, Color color)
    {
        if (ps == null) return;

        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
        {
            startColor = color
        };

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(ZeroValue, FullCircleRadians);
            float speed = maxSpeed * Random.Range(MinSpeedRatio, MaxSpeedRatio);
            emitParams.position = worldPos;
            emitParams.velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, ZeroValue);
            ps.Emit(emitParams, 1);
        }
    }
    #endregion
}
