using UnityEngine;

/// <summary>
/// Plays a snappy squash-and-stretch recoil animation when the attached TowerSystem fires.
/// </summary>
public class TowerJuiceFeedback : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public TowerSystem TargetTower { get; private set; }
    [field: SerializeField] public float Duration { get; private set; } = DefaultDuration;
    [field: SerializeField] public Vector2 SquashScale { get; private set; } = new Vector2(1.18f, 0.84f);

    private const float DefaultDuration = 0.12f;
    private const float ZeroTime = 0f;
    private const float FullProgress = 1f;

    private Vector3 _baseScale = Vector3.one;
    private float _elapsed;
    private bool _isAnimating;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetTower == null)
        {
            TargetTower = GetComponent<TowerSystem>();
        }

        _baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (TargetTower != null)
        {
            TargetTower.OnFired += HandleTowerFired;
        }
    }

    private void Update()
    {
        if (!_isAnimating) return;

        _elapsed += Time.deltaTime;
        float progress = Duration > ZeroTime ? Mathf.Clamp01(_elapsed / Duration) : FullProgress;
        Vector3 targetSquash = new Vector3(_baseScale.x * SquashScale.x, _baseScale.y * SquashScale.y, _baseScale.z);
        transform.localScale = Vector3.Lerp(targetSquash, _baseScale, progress);

        if (progress >= FullProgress)
        {
            transform.localScale = _baseScale;
            _isAnimating = false;
        }
    }

    private void OnDisable()
    {
        if (TargetTower != null)
        {
            TargetTower.OnFired -= HandleTowerFired;
        }

        _isAnimating = false;
        transform.localScale = _baseScale;
    }
    #endregion

    #region Private Methods
    private void HandleTowerFired()
    {
        _elapsed = ZeroTime;
        _isAnimating = true;
        transform.localScale = new Vector3(_baseScale.x * SquashScale.x, _baseScale.y * SquashScale.y, _baseScale.z);
    }
    #endregion
}
