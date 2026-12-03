using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages an object pool of world-space FloatingTextItems for enemy damage, critical hits, and gold drops.
/// </summary>
public class FloatingTextManager : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Pooling")]
    [field: SerializeField] public int InitialPoolSize { get; private set; } = DefaultPoolSize;

    [field: Header("Visual Settings")]
    [field: SerializeField] public Color NormalDamageColor { get; private set; } = Color.white;
    [field: SerializeField] public Color ArmorDamageColor { get; private set; } = new Color(0.45f, 0.85f, 1f, 1f);
    [field: SerializeField] public Color CritDamageColor { get; private set; } = new Color(1f, 0.65f, 0.1f, 1f);
    [field: SerializeField] public Color GoldDropColor { get; private set; } = new Color(1f, 0.86f, 0.15f, 1f);
    [field: SerializeField] public float NormalScale { get; private set; } = DefaultNormalScale;
    [field: SerializeField] public float CritScale { get; private set; } = DefaultCritScale;
    [field: SerializeField] public float GoldScale { get; private set; } = DefaultGoldScale;

    private const int DefaultPoolSize = 30;
    private const float DefaultNormalScale = 1f;
    private const float DefaultCritScale = 1.35f;
    private const float DefaultGoldScale = 1.15f;
    private const float DamageJitterRadius = 0.2f;
    private const float DamageHeightOffset = 0.35f;
    private const float GoldHeightOffset = 0.65f;
    private const string CritFormat = "{0:0}!";
    private const string NormalFormat = "{0:0}";
    private const string GoldFormat = "+{0}G";

    private readonly Queue<FloatingTextItem> _pool = new();
    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        PrewarmPool();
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
    private void PrewarmPool()
    {
        for (int i = 0; i < InitialPoolSize; i++)
        {
            CreatePoolItem();
        }
    }

    private FloatingTextItem CreatePoolItem()
    {
        GameObject itemObj = new GameObject(nameof(FloatingTextItem));
        itemObj.transform.SetParent(transform, false);
        itemObj.SetActive(false);

        FloatingTextItem item = itemObj.AddComponent<FloatingTextItem>();
        _pool.Enqueue(item);
        return item;
    }

    private FloatingTextItem GetFromPool()
    {
        if (_pool.Count == 0)
        {
            CreatePoolItem();
        }

        return _pool.Dequeue();
    }

    private void ReturnToPool(FloatingTextItem item)
    {
        if (item == null) return;

        _pool.Enqueue(item);
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        Enemy.OnAnyEnemyDamaged += HandleEnemyDamaged;
        Enemy.OnAnyEnemyGoldDropped += HandleEnemyGoldDropped;
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        Enemy.OnAnyEnemyDamaged -= HandleEnemyDamaged;
        Enemy.OnAnyEnemyGoldDropped -= HandleEnemyGoldDropped;
        _isSubscribed = false;
    }

    private void HandleEnemyDamaged(Vector3 worldPos, float damage, bool isCrit, bool hitArmor)
    {
        Vector3 offset = new Vector3(
            Random.Range(-DamageJitterRadius, DamageJitterRadius),
            DamageHeightOffset,
            0f);

        Color color = hitArmor
            ? ArmorDamageColor
            : (isCrit ? CritDamageColor : NormalDamageColor);

        float scale = isCrit ? CritScale : NormalScale;
        string text = string.Format(isCrit ? CritFormat : NormalFormat, Mathf.Max(1f, damage));

        GetFromPool().Play(text, worldPos + offset, color, scale, ReturnToPool);
    }

    private void HandleEnemyGoldDropped(Vector3 worldPos, int goldAmount)
    {
        Vector3 spawnPos = worldPos + new Vector3(0f, GoldHeightOffset, 0f);
        string text = string.Format(GoldFormat, goldAmount);

        GetFromPool().Play(text, spawnPos, GoldDropColor, GoldScale, ReturnToPool);
    }
    #endregion
}
