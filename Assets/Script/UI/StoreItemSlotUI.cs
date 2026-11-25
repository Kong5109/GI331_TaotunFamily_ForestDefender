using System;
using TMPro;
using UnityEngine;

/// <summary>
/// UI slot representing a single store product entry with Title, Image, Description, and Buy button.
/// </summary>
public class StoreItemSlotUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Product Data")]
    [field: SerializeField] public string ProductId { get; private set; }

    [field: Header("UI References")]
    [field: SerializeField] public TextMeshProUGUI TitleText { get; private set; }
    [field: SerializeField] public UnityEngine.UI.Image ItemImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI DescriptionText { get; private set; }
    [field: SerializeField] public UnityEngine.UI.Button BuyButton { get; private set; }
    [field: SerializeField] public TextMeshProUGUI BuyButtonText { get; private set; }

    public event Action<StoreItemSlotUI> OnBuyRequested;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        if (BuyButton != null)
        {
            BuyButton.onClick.AddListener(HandleBuyButtonClicked);
        }
    }

    private void OnDisable()
    {
        if (BuyButton != null)
        {
            BuyButton.onClick.RemoveListener(HandleBuyButtonClicked);
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Populates the slot display fields (title, icon, description, and buy button label).
    /// </summary>
    public void SetContent(string title, Sprite icon, string description, string buyLabel)
    {
        if (TitleText != null)
        {
            TitleText.text = title;
        }

        if (ItemImage != null)
        {
            ItemImage.sprite = icon;
            if (icon != null)
            {
                ItemImage.preserveAspect = true;
            }
        }

        if (DescriptionText != null)
        {
            DescriptionText.text = description;
        }

        if (BuyButtonText != null)
        {
            BuyButtonText.text = buyLabel;
        }
    }

    /// <summary>
    /// Enables or disables interaction on the Buy button.
    /// </summary>
    public void SetInteractable(bool isInteractable)
    {
        if (BuyButton != null)
        {
            BuyButton.interactable = isInteractable;
        }
    }
    #endregion

    #region Private Methods
    private void HandleBuyButtonClicked()
    {
        OnBuyRequested?.Invoke(this);
    }
    #endregion
}
