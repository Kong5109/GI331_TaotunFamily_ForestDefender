using UnityEngine;

/// <summary>
/// Pauses Time.timeScale when enabled and restores it when disabled or destroyed.
/// </summary>
public class GamePause : MonoBehaviour
{
    #region Variables & Properties
    private const float PausedTimeScale = 0f;
    private const float NormalTimeScale = 1f;

    private float _previousTimeScale = NormalTimeScale;
    private bool _isPausedByThis;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        PauseTime();
    }

    private void OnDisable()
    {
        ResumeTime();
    }

    private void OnDestroy()
    {
        ResumeTime();
    }
    #endregion

    #region Private Methods
    private void PauseTime()
    {
        if (_isPausedByThis) return;
        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        _previousTimeScale = Time.timeScale > PausedTimeScale ? Time.timeScale : NormalTimeScale;
        Time.timeScale = PausedTimeScale;
        _isPausedByThis = true;
    }

    private void ResumeTime()
    {
        if (!_isPausedByThis) return;

        _isPausedByThis = false;

        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        Time.timeScale = _previousTimeScale;
    }
    #endregion
}
