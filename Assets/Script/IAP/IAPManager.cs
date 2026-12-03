using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// Manages Unity IAP v5 StoreController lifecycle, product fetching, purchase flow, and reward fulfillment.
/// </summary>
public class IAPManager : MonoBehaviour
{
    #region Variables & Properties
    public static IAPManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<IAPManager>();
                if (instance == null)
                {
                    GameObject managerObject = new GameObject(nameof(IAPManager));
                    instance = managerObject.AddComponent<IAPManager>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    [field: Header("Product Configuration")]
    [field: SerializeField] public string Gem500ProductId { get; private set; } = DefaultGem500ProductId;
    [field: SerializeField] public int Gem500RewardAmount { get; private set; } = DefaultGem500RewardAmount;
    [field: SerializeField] public string DoubleGemProductId { get; private set; } = DefaultDoubleGemProductId;

    [field: Header("Testing")]
    [field: SerializeField] public bool UseFakeStore { get; private set; } = true;

    public bool IsInitialized { get; private set; }
    public bool IsPurchaseInProgress { get; private set; }

    public event Action<IReadOnlyList<Product>> OnProductsLoaded;
    public event Action<string> OnProductPurchased;
    public event Action<string, string> OnPurchaseError;
    public event Action<string> OnPurchaseDeferredEvent;

    private const string DefaultGem500ProductId = "gem_500";
    private const int DefaultGem500RewardAmount = 500;
    private const string DefaultDoubleGemProductId = "gem_x2";
    private const string FakeStoreName = "fake";
    private const int MinPurchaseQuantity = 1;
    private const int FirstItemIndex = 0;

    private static IAPManager instance;

    private StoreController _storeController;
    private readonly Dictionary<string, Product> _productsById = new();
    private readonly HashSet<string> _grantedTransactionIds = new();
    private bool _isStoreSubscribed;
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

        InitializeStoreAsync();
    }

    private void OnDestroy()
    {
        UnsubscribeStoreEvents();

        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Returns the cached Product metadata for the specified product ID, or null if not fetched yet.
    /// </summary>
    public Product GetProduct(string productId)
    {
        if (string.IsNullOrEmpty(productId)) return null;

        return _productsById.TryGetValue(productId, out Product product) ? product : null;
    }

    /// <summary>
    /// Returns true when the specified product is a non-consumable already owned by the player.
    /// </summary>
    public bool IsProductOwned(string productId)
    {
        if (string.IsNullOrEmpty(productId)) return false;

        return productId == DoubleGemProductId && PlayerSaveDataController.Instance.HasDoubleGem;
    }

    /// <summary>
    /// Initiates a purchase flow for the given product ID.
    /// </summary>
    public void PurchaseProduct(string productId)
    {
        if (!IsInitialized || IsPurchaseInProgress || string.IsNullOrEmpty(productId) || IsProductOwned(productId))
        {
            return;
        }

        if (!_productsById.TryGetValue(productId, out Product product) || product == null)
        {
            return;
        }

        IsPurchaseInProgress = true;
        _storeController.PurchaseProduct(product);
    }
    #endregion

    #region Private Methods
    private async void InitializeStoreAsync()
    {
        _storeController = UseFakeStore
            ? UnityIAPServices.StoreController(FakeStoreName)
            : UnityIAPServices.StoreController();
        SubscribeStoreEvents();

        try
        {
            await _storeController.Connect();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Failed to connect to Unity IAP store: {ex.Message}");
        }
    }

    private void SubscribeStoreEvents()
    {
        if (_storeController == null || _isStoreSubscribed) return;

        _storeController.OnStoreConnected += HandleStoreConnected;
        _storeController.OnStoreDisconnected += HandleStoreDisconnected;
        _storeController.OnProductsFetched += HandleProductsFetched;
        _storeController.OnProductsFetchFailed += HandleProductsFetchFailed;
        _storeController.OnPurchasesFetched += HandlePurchasesFetched;
        _storeController.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
        _storeController.OnPurchasePending += HandlePurchasePending;
        _storeController.OnPurchaseConfirmed += HandlePurchaseConfirmed;
        _storeController.OnPurchaseFailed += HandlePurchaseFailed;
        _storeController.OnPurchaseDeferred += HandlePurchaseDeferred;
        _storeController.OnCheckEntitlement += HandleCheckEntitlement;

        _isStoreSubscribed = true;
    }

    private void UnsubscribeStoreEvents()
    {
        if (_storeController == null || !_isStoreSubscribed) return;

        _storeController.OnStoreConnected -= HandleStoreConnected;
        _storeController.OnStoreDisconnected -= HandleStoreDisconnected;
        _storeController.OnProductsFetched -= HandleProductsFetched;
        _storeController.OnProductsFetchFailed -= HandleProductsFetchFailed;
        _storeController.OnPurchasesFetched -= HandlePurchasesFetched;
        _storeController.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
        _storeController.OnPurchasePending -= HandlePurchasePending;
        _storeController.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
        _storeController.OnPurchaseFailed -= HandlePurchaseFailed;
        _storeController.OnPurchaseDeferred -= HandlePurchaseDeferred;
        _storeController.OnCheckEntitlement -= HandleCheckEntitlement;

        _isStoreSubscribed = false;
    }

    private void HandleStoreConnected()
    {
        if (_storeController == null) return;

        List<ProductDefinition> definitions = new()
        {
            new ProductDefinition(Gem500ProductId, ProductType.Consumable),
            new ProductDefinition(DoubleGemProductId, ProductType.NonConsumable)
        };

        _storeController.FetchProducts(definitions);
    }

    private void HandleStoreDisconnected(StoreConnectionFailureDescription failure)
    {
        IsInitialized = false;
        IsPurchaseInProgress = false;
    }

    private void HandleProductsFetched(List<Product> products)
    {
        _productsById.Clear();

        if (products != null)
        {
            for (int i = 0; i < products.Count; i++)
            {
                Product product = products[i];
                if (product?.definition == null || string.IsNullOrEmpty(product.definition.id)) continue;

                _productsById[product.definition.id] = product;
            }
        }

        IsInitialized = true;
        _storeController.FetchPurchases();

        if (_productsById.TryGetValue(DoubleGemProductId, out Product doubleGemProduct))
        {
            _storeController.CheckEntitlement(doubleGemProduct);
        }

        OnProductsLoaded?.Invoke(products);
    }

    private void HandleProductsFetchFailed(ProductFetchFailed failure)
    {
        IsInitialized = false;
    }

    private void HandlePurchasesFetched(Orders orders)
    {
        if (orders?.ConfirmedOrders == null) return;

        for (int i = 0; i < orders.ConfirmedOrders.Count; i++)
        {
            ConfirmedOrder confirmedOrder = orders.ConfirmedOrders[i];
            IReadOnlyList<CartItem> items = confirmedOrder?.CartOrdered?.Items();
            if (items == null) continue;

            for (int j = 0; j < items.Count; j++)
            {
                string productId = items[j]?.Product?.definition?.id;
                if (productId == DoubleGemProductId)
                {
                    UnlockDoubleGemIfNeeded();
                }
            }
        }
    }

    private void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
    }

    private void HandlePurchasePending(PendingOrder pendingOrder)
    {
        if (pendingOrder == null) return;

        string transactionId = pendingOrder.Info?.TransactionID;
        IReadOnlyList<CartItem> items = pendingOrder.CartOrdered?.Items();
        List<string> grantedProductIds = new();

        if (items != null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                CartItem item = items[i];
                string productId = item?.Product?.definition?.id;
                if (string.IsNullOrEmpty(productId)) continue;

                int quantity = Mathf.Max(MinPurchaseQuantity, item.Quantity);
                if (GrantProductReward(productId, quantity, transactionId))
                {
                    grantedProductIds.Add(productId);
                }
            }
        }

        _storeController.ConfirmPurchase(pendingOrder);
        IsPurchaseInProgress = false;

        for (int i = 0; i < grantedProductIds.Count; i++)
        {
            OnProductPurchased?.Invoke(grantedProductIds[i]);
        }
    }

    private void HandlePurchaseConfirmed(Order order)
    {
        IsPurchaseInProgress = false;

        if (order is FailedOrder failedOrder)
        {
            string productId = ExtractFirstProductId(failedOrder);
            OnPurchaseError?.Invoke(productId, $"{failedOrder.FailureReason}: {failedOrder.Details}");
        }
    }

    private void HandlePurchaseFailed(FailedOrder failedOrder)
    {
        IsPurchaseInProgress = false;
        string productId = ExtractFirstProductId(failedOrder);
        string details = failedOrder != null ? $"{failedOrder.FailureReason}: {failedOrder.Details}" : string.Empty;
        OnPurchaseError?.Invoke(productId, details);
    }

    private void HandlePurchaseDeferred(DeferredOrder deferredOrder)
    {
        IsPurchaseInProgress = false;
        string productId = ExtractFirstProductId(deferredOrder);
        OnPurchaseDeferredEvent?.Invoke(productId);
    }

    private void HandleCheckEntitlement(Entitlement entitlement)
    {
        if (entitlement?.Product?.definition?.id == DoubleGemProductId &&
            entitlement.Status == EntitlementStatus.FullyEntitled)
        {
            UnlockDoubleGemIfNeeded();
        }
    }

    private bool GrantProductReward(string productId, int quantity, string transactionId)
    {
        if (productId == Gem500ProductId)
        {
            if (!string.IsNullOrEmpty(transactionId) && !_grantedTransactionIds.Add(transactionId))
            {
                return false;
            }

            PlayerSaveDataController.Instance.AddGem(Gem500RewardAmount * quantity);
            return true;
        }

        if (productId == DoubleGemProductId)
        {
            PlayerSaveDataController.Instance.UnlockDoubleGem();
            return true;
        }

        return false;
    }

    private void UnlockDoubleGemIfNeeded()
    {
        if (PlayerSaveDataController.Instance.HasDoubleGem) return;

        PlayerSaveDataController.Instance.UnlockDoubleGem();
        OnProductPurchased?.Invoke(DoubleGemProductId);
    }

    private string ExtractFirstProductId(Order order)
    {
        IReadOnlyList<CartItem> items = order?.CartOrdered?.Items();
        if (items == null || items.Count <= FirstItemIndex) return string.Empty;

        return items[FirstItemIndex]?.Product?.definition?.id ?? string.Empty;
    }
    #endregion
}
