using UnityEngine;

/// <summary>
/// Placeholder status effect component attached dynamically to an Enemy via AddComponent.
/// Automatically removes itself when the pooled Enemy is disabled.
/// </summary>
public class EnemyStatusEffect : MonoBehaviour
{
    #region Variables & Properties
    public float RemainingDuration { get; private set; }

    private const float ZeroDuration = 0f;
    #endregion

    #region Unity Lifecycle Methods
    private void Update()
    {
        if (RemainingDuration <= ZeroDuration) return;

        RemainingDuration -= Time.deltaTime;
        if (RemainingDuration <= ZeroDuration)
        {
            Debug.Log($"{nameof(EnemyStatusEffect)} expired on {gameObject.name}.");
            Destroy(this);
        }
    }

    private void OnDisable()
    {
        Destroy(this);
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Applies or refreshes the effect duration and logs attachment for verification.
    /// </summary>
    public void ApplyEffect(float duration)
    {
        RemainingDuration = Mathf.Max(RemainingDuration, duration);
        Debug.Log($"{nameof(EnemyStatusEffect)} applied to {gameObject.name} for {RemainingDuration:0.##}s.");
    }
    #endregion
}

