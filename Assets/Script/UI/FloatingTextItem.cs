using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Pooled world-space floating text popup that rises and fades out before returning to its pool.
/// </summary>
public class FloatingTextItem : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public TextMeshPro TextMesh { get; private set; }

    private const float DefaultDuration = 0.75f;
    private const float DefaultFloatSpeed = 1.25f;
    private const float ZeroTime = 0f;
    private const float FullAlpha = 1f;
    private const float ZeroAlpha = 0f;
    private const float FadeStartNormalizedTime = 0.45f;
    private const int SortingOrderValue = 100;

    private Action<FloatingTextItem> _returnToPool;
    private Color _baseColor;
    private float _elapsed;
    private float _duration;
    private float _floatSpeed;
    private bool _isPlaying;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        EnsureTextMesh();
    }

    private void Update()
    {
        if (!_isPlaying) return;

        _elapsed += Time.deltaTime;
        transform.position += Vector3.up * (_floatSpeed * Time.deltaTime);

        float normalized = _duration > ZeroTime ? Mathf.Clamp01(_elapsed / _duration) : FullAlpha;
        if (normalized >= FadeStartNormalizedTime)
        {
            float fadeProgress = (normalized - FadeStartNormalizedTime) / (FullAlpha - FadeStartNormalizedTime);
            Color faded = _baseColor;
            faded.a = Mathf.Lerp(FullAlpha, ZeroAlpha, fadeProgress);
            TextMesh.color = faded;
        }

        if (_elapsed >= _duration)
        {
            _isPlaying = false;
            gameObject.SetActive(false);
            _returnToPool?.Invoke(this);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Initializes and plays the floating text at the target world position.
    /// </summary>
    public void Play(
        string text,
        Vector3 worldPosition,
        Color color,
        float scale,
        Action<FloatingTextItem> returnCallback,
        float duration = DefaultDuration,
        float floatSpeed = DefaultFloatSpeed)
    {
        EnsureTextMesh();

        transform.position = worldPosition;
        transform.localScale = Vector3.one * scale;

        _baseColor = color;
        _baseColor.a = FullAlpha;
        TextMesh.text = text;
        TextMesh.color = _baseColor;

        _elapsed = ZeroTime;
        _duration = duration;
        _floatSpeed = floatSpeed;
        _returnToPool = returnCallback;
        _isPlaying = true;

        gameObject.SetActive(true);
    }
    #endregion

    #region Private Methods
    private void EnsureTextMesh()
    {
        if (TextMesh != null) return;

        TextMesh = GetComponent<TextMeshPro>();
        if (TextMesh == null)
        {
            TextMesh = gameObject.AddComponent<TextMeshPro>();
        }

        TextMesh.alignment = TextAlignmentOptions.Center;
        TextMesh.fontSize = 4f;
        TextMesh.fontStyle = FontStyles.Bold;
        TextMesh.sortingOrder = SortingOrderValue;
    }
    #endregion
}
