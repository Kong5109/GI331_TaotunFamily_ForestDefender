using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// Connects IAPManager product metadata and purchase actions to StoreUIController slots.
/// </summary>
public class IAPStorePresenter : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("References")]
    [field: SerializeField] public StoreUIController StoreControllerUI { get; private set; }

    [field: Header("Labels")]
    [field: SerializeField] public string OwnedLabel { get; private set; } = DefaultOwnedLabel;
    [field: SerializeField] public string PendingLabel { get; private set; } = DefaultPendingLabel;

    private const string DefaultOwnedLabel = "OWNED";
    private const string DefaultPendingLabel = "PENDING";

    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (StoreControllerUI == null)
        {
            StoreControllerUI = GetComponent<StoreUIController>();
        }
    }

    private void OnEnable()
    {
        SubscribeEvents();
        RefreshAllSlots();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Refreshes Title, Description, Price/Owned status, and Buy interactability for every Store slot.
    /// </summary>
    public void RefreshAllSlots()
    {
        if (StoreControllerUI == null) return;

        IAPManager iapManager = IAPManager.Instance;
        IReadOnlyList<StoreItemSlotUI> slots = StoreControllerUI.ItemSlots;

        for (int i = 0; i < slots.Count; i++)
        {
            StoreItemSlotUI slot = slots[i];
            if (slot == null || string.IsNullOrEmpty(slot.ProductId)) continue;

            UpdateSlot(slot, iapManager);
        }
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        if (StoreControllerUI != null)
        {
            StoreControllerUI.OnItemBuyRequested += HandleItemBuyRequested;
        }

        IAPManager iapManager = IAPManager.Instance;
        iapManager.OnProductsLoaded += HandleProductsLoaded;
        iapManager.OnProductPurchased += HandleProductPurchased;
        iapManager.OnPurchaseError += HandlePurchaseError;
        iapManager.OnPurchaseDeferredEvent += HandlePurchaseDeferred;

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (StoreControllerUI != null)
        {
            StoreControllerUI.OnItemBuyRequested -= HandleItemBuyRequested;
        }

        if (IAPManager.HasInstance)
        {
            IAPManager iapManager = IAPManager.Instance;
            iapManager.OnProductsLoaded -= HandleProductsLoaded;
            iapManager.OnProductPurchased -= HandleProductPurchased;
            iapManager.OnPurchaseError -= HandlePurchaseError;
            iapManager.OnPurchaseDeferredEvent -= HandlePurchaseDeferred;
        }

        _isSubscribed = false;
    }

    private void UpdateSlot(StoreItemSlotUI slot, IAPManager iapManager)
    {
        Product product = iapManager.GetProduct(slot.ProductId);
        bool isOwned = iapManager.IsProductOwned(slot.ProductId);

        if (product != null)
        {
            string title = !string.IsNullOrEmpty(product.metadata.localizedTitle)
                ? product.metadata.localizedTitle
                : (slot.TitleText != null ? slot.TitleText.text : string.Empty);

            string description = !string.IsNullOrEmpty(product.metadata.localizedDescription)
                ? product.metadata.localizedDescription
                : (slot.DescriptionText != null ? slot.DescriptionText.text : string.Empty);

            string fallbackBuyLabel = slot.BuyButtonText != null ? slot.BuyButtonText.text : string.Empty;
            string buyLabel = isOwned
                ? OwnedLabel
                : (!string.IsNullOrEmpty(product.metadata.localizedPriceString)
                    ? product.metadata.localizedPriceString
                    : fallbackBuyLabel);
            Sprite icon = slot.ItemImage != null ? slot.ItemImage.sprite : null;

            slot.SetContent(title, icon, description, buyLabel);
            slot.SetInteractable(!isOwned && product.availableToPurchase);
            return;
        }

        if (isOwned && slot.BuyButtonText != null)
        {
            slot.BuyButtonText.text = OwnedLabel;
        }

        slot.SetInteractable(false);
    }

    private void HandleItemBuyRequested(StoreItemSlotUI slot)
    {
        if (slot == null || string.IsNullOrEmpty(slot.ProductId)) return;

        IAPManager.Instance.PurchaseProduct(slot.ProductId);
    }

    private void HandleProductsLoaded(IReadOnlyList<Product> _)
    {
        RefreshAllSlots();
    }

    private void HandleProductPurchased(string _)
    {
        RefreshAllSlots();
    }

    private void HandlePurchaseError(string _, string __)
    {
        RefreshAllSlots();
    }

    private void HandlePurchaseDeferred(string productId)
    {
        StoreItemSlotUI slot = FindSlotByProductId(productId);
        if (slot == null) return;

        if (slot.BuyButtonText != null)
        {
            slot.BuyButtonText.text = PendingLabel;
        }

        slot.SetInteractable(false);
    }

    private StoreItemSlotUI FindSlotByProductId(string productId)
    {
        if (StoreControllerUI == null || string.IsNullOrEmpty(productId)) return null;

        IReadOnlyList<StoreItemSlotUI> slots = StoreControllerUI.ItemSlots;
        for (int i = 0; i < slots.Count; i++)
        {
            StoreItemSlotUI slot = slots[i];
            if (slot != null && slot.ProductId == productId)
            {
                return slot;
            }
        }

        return null;
    }
    #endregion
}
