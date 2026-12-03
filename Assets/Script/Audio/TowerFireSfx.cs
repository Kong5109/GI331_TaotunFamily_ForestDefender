using UnityEngine;

/// <summary>
/// Sub-script attached to Tower prefabs to play the tower's firing SFX via SoundManager.
/// Supports both one-shot firing sounds and looping sustained-fire clips (e.g. MiniGun).
/// </summary>
public class TowerFireSfx : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public TowerSystem TargetTower { get; private set; }
    [field: SerializeField] public SoundId FireSfxId { get; private set; } = SoundId.FireArrow;
    [field: SerializeField] public bool UseLoopingFireAudio { get; private set; }

    private const float ZeroTimeScale = 0f;

    private AudioSource _loopSource;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetTower == null)
        {
            TargetTower = GetComponent<TowerSystem>();
        }

        if (UseLoopingFireAudio)
        {
            EnsureLoopSource();
        }
    }

    private void OnEnable()
    {
        if (!UseLoopingFireAudio && TargetTower != null)
        {
            TargetTower.OnFired += HandleTowerFired;
        }
    }

    private void Update()
    {
        if (!UseLoopingFireAudio || TargetTower == null) return;

        bool shouldPlay = Time.timeScale > ZeroTimeScale &&
                          TargetTower.CurrentState == TowerState.Attack &&
                          TargetTower.CurrentTarget != null &&
                          !TargetTower.CurrentTarget.IsDead;

        if (shouldPlay)
        {
            PlayLoopingAudio();
        }
        else
        {
            StopLoopingAudio();
        }
    }

    private void OnDisable()
    {
        if (TargetTower != null)
        {
            TargetTower.OnFired -= HandleTowerFired;
        }

        StopLoopingAudio();
    }
    #endregion

    #region Private Methods
    private void HandleTowerFired()
    {
        SoundManager.Instance.PlaySfx(FireSfxId);
    }

    private void EnsureLoopSource()
    {
        if (_loopSource != null) return;

        _loopSource = GetComponent<AudioSource>();
        if (_loopSource == null)
        {
            _loopSource = gameObject.AddComponent<AudioSource>();
        }

        _loopSource.playOnAwake = false;
        _loopSource.loop = true;
    }

    private void PlayLoopingAudio()
    {
        EnsureLoopSource();
        if (_loopSource.isPlaying) return;

        if (SoundManager.Instance.TryGetSfxClip(FireSfxId, out AudioClip clip, out float volume))
        {
            _loopSource.clip = clip;
            _loopSource.volume = volume;
            _loopSource.Play();
        }
    }

    private void StopLoopingAudio()
    {
        if (_loopSource != null && _loopSource.isPlaying)
        {
            _loopSource.Stop();
        }
    }
    #endregion
}
