using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sub-script attached to any UI Button to play a configured SoundId via SoundManager on click.
/// </summary>
public class UIButtonSfx : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Button TargetButton { get; private set; }
    [field: SerializeField] public SoundId SfxId { get; private set; } = SoundId.UiClick;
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
            TargetButton.onClick.AddListener(HandleClicked);
        }
    }

    private void OnDisable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.RemoveListener(HandleClicked);
        }
    }
    #endregion

    #region Private Methods
    private void HandleClicked()
    {
        SoundManager.Instance.PlaySfx(SfxId);
    }
    #endregion
}
