using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Loads a target Unity scene by name when the assigned UI Button is clicked.
/// </summary>
public class ButtonLevelSender : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Button TargetButton { get; private set; }
    [field: SerializeField] public string SceneName { get; private set; }

    private const float NormalTimeScale = 1f;

    private bool _isLoading;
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
            TargetButton.onClick.AddListener(LoadTargetScene);
        }
    }

    private void OnDisable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.RemoveListener(LoadTargetScene);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Resets time scale and loads the configured SceneName if it is valid and in Build Settings.
    /// </summary>
    public void LoadTargetScene()
    {
        if (_isLoading) return;

        if (string.IsNullOrWhiteSpace(SceneName))
        {
            Debug.LogWarning($"{nameof(ButtonLevelSender)} on {gameObject.name}: SceneName is empty.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(SceneName))
        {
            Debug.LogWarning($"{nameof(ButtonLevelSender)} on {gameObject.name}: Scene '{SceneName}' cannot be loaded. Check Build Settings.");
            return;
        }

        _isLoading = true;
        Time.timeScale = NormalTimeScale;
        SceneManager.LoadScene(SceneName);
    }
    #endregion
}
