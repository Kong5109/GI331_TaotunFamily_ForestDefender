using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the Clear Player Data button and its Confirmation Popup on the MainMenu.
/// </summary>
public class ClearPlayerDataUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Button ClearDataButton { get; private set; }
    [field: SerializeField] public GameObject ConfirmationPopup { get; private set; }
    [field: SerializeField] public Button ConfirmButton { get; private set; }
    [field: SerializeField] public Button CancelButton { get; private set; }

    public bool IsPopupOpen => ConfirmationPopup != null && ConfirmationPopup.activeSelf;

    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (ClearDataButton == null)
        {
            ClearDataButton = GetComponent<Button>();
        }

        SetPopupVisible(false);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        SetPopupVisible(false);
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Opens the clear-data confirmation popup.
    /// </summary>
    public void OpenPopup()
    {
        SetPopupVisible(true);
    }

    /// <summary>
    /// Closes the clear-data confirmation popup without modifying player data.
    /// </summary>
    public void ClosePopup()
    {
        SetPopupVisible(false);
    }

    /// <summary>
    /// Clears player save data via PlayerSaveDataController and closes the confirmation popup.
    /// </summary>
    public void ConfirmClearData()
    {
        SetPopupVisible(false);
        PlayerSaveDataController.Instance.ResetData();
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        if (ClearDataButton != null)
        {
            ClearDataButton.onClick.AddListener(HandleClearDataClicked);
        }

        if (ConfirmButton != null)
        {
            ConfirmButton.onClick.AddListener(HandleConfirmClicked);
        }

        if (CancelButton != null)
        {
            CancelButton.onClick.AddListener(HandleCancelClicked);
        }

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (ClearDataButton != null)
        {
            ClearDataButton.onClick.RemoveListener(HandleClearDataClicked);
        }

        if (ConfirmButton != null)
        {
            ConfirmButton.onClick.RemoveListener(HandleConfirmClicked);
        }

        if (CancelButton != null)
        {
            CancelButton.onClick.RemoveListener(HandleCancelClicked);
        }

        _isSubscribed = false;
    }

    private void SetPopupVisible(bool isVisible)
    {
        if (ConfirmationPopup == null || ConfirmationPopup.activeSelf == isVisible) return;

        ConfirmationPopup.SetActive(isVisible);
    }

    private void HandleClearDataClicked()
    {
        OpenPopup();
    }

    private void HandleConfirmClicked()
    {
        ConfirmClearData();
    }

    private void HandleCancelClicked()
    {
        ClosePopup();
    }
    #endregion
}
