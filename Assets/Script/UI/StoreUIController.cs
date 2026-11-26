using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Controls the Store UI panel, displays current player Gems, and forwards slot Buy requests.
/// </summary>
public class StoreUIController : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public TextMeshProUGUI PlayerGemText { get; private set; }
    [field: SerializeField] public UnityEngine.UI.ScrollRect StoreScrollRect { get; private set; }
    [field: SerializeField] public List<StoreItemSlotUI> ItemSlots { get; private set; } = new();

    public event Action<StoreItemSlotUI> OnItemBuyRequested;

    private const float ScrollLeftNormalizedPosition = 0f;
    private const string GemDisplayFormat = "GEM : {0:N0}";

    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        SubscribeEvents();
        RefreshGemDisplay();
        ResetScrollPosition();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Updates the Gem display text from PlayerSaveDataController.
    /// </summary>
    public void RefreshGemDisplay()
    {
        int currentGem = PlayerSaveDataController.Instance.Gem;
        UpdateGemText(currentGem);
    }

    /// <summary>
    /// Resets the horizontal store ScrollRect back to the left edge.
    /// </summary>
    public void ResetScrollPosition()
    {
        if (StoreScrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        StoreScrollRect.horizontalNormalizedPosition = ScrollLeftNormalizedPosition;
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        for (int i = 0; i < ItemSlots.Count; i++)
        {
            StoreItemSlotUI slot = ItemSlots[i];
            if (slot != null)
            {
                slot.OnBuyRequested += HandleSlotBuyRequested;
            }
        }

        PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
        saveController.OnGemChanged += HandleGemChanged;
        saveController.OnDataCleared += HandleDataCleared;
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        for (int i = 0; i < ItemSlots.Count; i++)
        {
            StoreItemSlotUI slot = ItemSlots[i];
            if (slot != null)
            {
                slot.OnBuyRequested -= HandleSlotBuyRequested;
            }
        }

        if (PlayerSaveDataController.HasInstance)
        {
            PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
            saveController.OnGemChanged -= HandleGemChanged;
            saveController.OnDataCleared -= HandleDataCleared;
        }

        _isSubscribed = false;
    }

    private void UpdateGemText(int currentGem)
    {
        if (PlayerGemText == null) return;

        PlayerGemText.text = string.Format(GemDisplayFormat, currentGem);
    }

    private void HandleGemChanged(int currentGem)
    {
        UpdateGemText(currentGem);
    }

    private void HandleDataCleared()
    {
        RefreshGemDisplay();
    }

    private void HandleSlotBuyRequested(StoreItemSlotUI slot)
    {
        if (slot == null) return;

        OnItemBuyRequested?.Invoke(slot);
    }
    #endregion
}
