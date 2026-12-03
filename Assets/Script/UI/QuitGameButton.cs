using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Saves player data and exits the application (or stops Play Mode in the Unity Editor) on click.
/// </summary>
public class QuitGameButton : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Button TargetButton { get; private set; }
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetButton == null)
        {
            TargetButton = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.AddListener(QuitGame);
        }
    }

    private void OnDisable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.RemoveListener(QuitGame);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Flushes player save data and exits the game.
    /// </summary>
    public void QuitGame()
    {
        if (PlayerSaveDataController.HasInstance)
        {
            PlayerSaveDataController.Instance.SaveData();
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion
}
