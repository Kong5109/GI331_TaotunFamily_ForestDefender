using UnityEngine;

/// <summary>
/// Sub-script placed in a scene to start the scene's BGM via SoundManager.
/// </summary>
public class SceneBgmPlayer : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public SoundId BgmId { get; private set; } = SoundId.BgmMenu;
    #endregion

    #region Unity Lifecycle Methods
    private void Start()
    {
        SoundManager.Instance.PlayBgm(BgmId);
    }
    #endregion
}
