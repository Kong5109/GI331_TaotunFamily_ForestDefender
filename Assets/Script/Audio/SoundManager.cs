using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SoundEntry
{
    [field: SerializeField] public SoundId Id { get; set; }
    [field: SerializeField] public AudioClip Clip { get; set; }
    [field: SerializeField] [field: Range(0f, 1f)] public float Volume { get; set; } = 1f;
    [field: SerializeField] [field: Min(0f)] public float CooldownSeconds { get; set; } = 0f;
}

/// <summary>
/// Central persistent Singleton audio hub managing BGM and SFX playback with per-sound cooldown throttling.
/// </summary>
public class SoundManager : MonoBehaviour
{
    #region Variables & Properties
    public static SoundManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<SoundManager>();
                if (instance == null)
                {
                    GameObject managerObject = new GameObject(nameof(SoundManager));
                    instance = managerObject.AddComponent<SoundManager>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    [field: Header("Audio Sources")]
    [field: SerializeField] public AudioSource BgmSource { get; private set; }
    [field: SerializeField] public AudioSource SfxSource { get; private set; }

    [field: Header("Master Volumes")]
    [field: SerializeField] [field: Range(0f, 1f)] public float BgmVolume { get; private set; } = DefaultBgmVolume;
    [field: SerializeField] [field: Range(0f, 1f)] public float SfxVolume { get; private set; } = DefaultSfxVolume;

    [field: Header("Sound Library")]
    [field: SerializeField] public List<SoundEntry> Sounds { get; private set; } = new();

    private const float DefaultBgmVolume = 0.6f;
    private const float DefaultSfxVolume = 1f;
    private const float ZeroTime = 0f;

    private static SoundManager instance;

    private readonly Dictionary<SoundId, SoundEntry> _soundLookup = new();
    private readonly Dictionary<SoundId, float> _lastPlayedTimeById = new();
    private SoundId _currentBgmId = SoundId.None;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        EnsureAudioSources();
        RebuildLookup();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Plays a one-shot SFX by SoundId, respecting any configured cooldown.
    /// </summary>
    public void PlaySfx(SoundId id)
    {
        if (id == SoundId.None) return;

        if (!_soundLookup.TryGetValue(id, out SoundEntry entry) || entry.Clip == null) return;

        if (entry.CooldownSeconds > ZeroTime &&
            _lastPlayedTimeById.TryGetValue(id, out float lastTime) &&
            Time.unscaledTime - lastTime < entry.CooldownSeconds)
        {
            return;
        }

        _lastPlayedTimeById[id] = Time.unscaledTime;
        SfxSource.PlayOneShot(entry.Clip, entry.Volume * SfxVolume);
    }

    /// <summary>
    /// Plays a looping BGM track by SoundId; keeps playing if the same track is already active.
    /// </summary>
    public void PlayBgm(SoundId id)
    {
        if (id == SoundId.None) return;

        if (_currentBgmId == id && BgmSource.isPlaying) return;

        if (!_soundLookup.TryGetValue(id, out SoundEntry entry) || entry.Clip == null) return;

        _currentBgmId = id;
        BgmSource.clip = entry.Clip;
        BgmSource.volume = entry.Volume * BgmVolume;
        BgmSource.loop = true;
        BgmSource.Play();
    }

    /// <summary>
    /// Stops the currently playing BGM track.
    /// </summary>
    public void StopBgm()
    {
        _currentBgmId = SoundId.None;
        if (BgmSource != null)
        {
            BgmSource.Stop();
        }
    }

    /// <summary>
    /// Retrieves the AudioClip and effective SFX volume for a given SoundId.
    /// </summary>
    public bool TryGetSfxClip(SoundId id, out AudioClip clip, out float effectiveVolume)
    {
        if (id != SoundId.None && _soundLookup.TryGetValue(id, out SoundEntry entry) && entry.Clip != null)
        {
            clip = entry.Clip;
            effectiveVolume = entry.Volume * SfxVolume;
            return true;
        }

        clip = null;
        effectiveVolume = 0f;
        return false;
    }

    /// <summary>
    /// Rebuilds the internal SoundId lookup dictionary after Inspector or editor changes.
    /// </summary>
    public void RebuildLookup()
    {
        _soundLookup.Clear();
        for (int i = 0; i < Sounds.Count; i++)
        {
            SoundEntry entry = Sounds[i];
            if (entry == null || entry.Id == SoundId.None) continue;

            _soundLookup[entry.Id] = entry;
        }
    }
    #endregion

    #region Private Methods
    private void EnsureAudioSources()
    {
        if (BgmSource == null)
        {
            BgmSource = gameObject.AddComponent<AudioSource>();
            BgmSource.playOnAwake = false;
            BgmSource.loop = true;
        }

        if (SfxSource == null)
        {
            SfxSource = gameObject.AddComponent<AudioSource>();
            SfxSource.playOnAwake = false;
            SfxSource.loop = false;
        }
    }
    #endregion
}
