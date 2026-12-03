using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuffShopUI : MonoBehaviour
{
    #region Variables & Properties
    public BuffSO SelectedShopBuff { get; private set; }
    public BuffInventory SelectedInventorySlot { get; private set; }

    public event Action<BuffSO> OnBuffPurchased;
    public event Action<BuffSO, int> OnBuffSold;

    [Header("Shop Setup")]
    [SerializeField] private List<BuffSO> availableBuffSOs = new();
    [SerializeField] private Transform slotHolder;
    [SerializeField] private BuffSlot slotTemplate;

    [Header("Connected UI")]
    [SerializeField] private BuffInfo buffInfo;
    [SerializeField] private List<BuffInventory> buffInventories = new();
    [SerializeField] private Button buyButton;
    [SerializeField] private Button sellButton;

    [Header("Shop Settings")]
    [SerializeField] private float sellRefundRatio = 0.5f;
    [SerializeField] private Color affordableTextColor = Color.white;
    [SerializeField] private Color unaffordableTextColor = new Color(1f, 0.32f, 0.32f, 1f);
    [SerializeField] private Color sellRefundTextColor = new Color(1f, 0.85f, 0.25f, 1f);

    private const string BuyCostFormat = "BUY ({0}G)";
    private const string SellRefundFormat = "SELL (+{0}G)";
    private const string InventoryFullLabel = "FULL";

    private readonly List<BuffSlot> spawnedShopSlots = new();
    private TMPro.TextMeshProUGUI buyButtonText;
    private TMPro.TextMeshProUGUI sellButtonText;
    private bool isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (slotTemplate != null && slotTemplate.gameObject.scene.IsValid())
        {
            slotTemplate.gameObject.SetActive(false);
        }

        if (buyButton != null)
        {
            buyButtonText = buyButton.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        }

        if (sellButton != null)
        {
            sellButtonText = sellButton.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        }

        SetupShopSlots();
    }

    private void OnEnable()
    {
        SubscribeEvents();

        int currentGold = GameSession.Instance != null ? GameSession.Instance.CurrentGold : 0;
        RefreshShopSlotsAffordability(currentGold);
        UpdateBuyButtonState();
    }

    private void Start()
    {
        ClearSelectionAndHideUI();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Public Methods
    public void SetupShopSlots()
    {
        if (slotTemplate == null || slotHolder == null) return;

        UnsubscribeSlotList(spawnedShopSlots);

        for (int i = 0; i < availableBuffSOs.Count; i++)
        {
            BuffSO buffData = availableBuffSOs[i];
            if (buffData == null) continue;

            BuffSlot newSlot = Instantiate(slotTemplate, slotHolder);
            newSlot.SetData(buffData);
            spawnedShopSlots.Add(newSlot);
        }

        if (isActiveAndEnabled)
        {
            SubscribeSlotList(spawnedShopSlots);
        }
    }

    public void BuySelectedBuff()
    {
        if (SelectedShopBuff == null) return;

        BuffInventory emptySlot = FindFirstEmptyInventorySlot();
        if (emptySlot == null) return;

        if (GameSession.Instance == null || !GameSession.Instance.TrySpendGold(SelectedShopBuff.Cost)) return;

        emptySlot.SetData(SelectedShopBuff);
        GameSession.Instance.UpdateBuffStats(buffInventories);
        OnBuffPurchased?.Invoke(SelectedShopBuff);

        UpdateBuyButtonState();
    }

    public void SellSelectedBuff()
    {
        if (SelectedInventorySlot == null || SelectedInventorySlot.IsEmpty) return;

        BuffSO soldBuff = SelectedInventorySlot.BuffData;
        int refundAmount = Mathf.RoundToInt(soldBuff.Cost * sellRefundRatio);

        SelectedInventorySlot.Clear();

        if (GameSession.Instance != null)
        {
            GameSession.Instance.AddGold(refundAmount);
            GameSession.Instance.UpdateBuffStats(buffInventories);
        }

        OnBuffSold?.Invoke(soldBuff, refundAmount);

        ClearSelectionAndHideUI();
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (isSubscribed) return;

        SubscribeSlotList(spawnedShopSlots);

        for (int i = 0; i < buffInventories.Count; i++)
        {
            if (buffInventories[i] != null)
            {
                buffInventories[i].OnSlotClicked += HandleInventorySlotClicked;
            }
        }

        if (buyButton != null)
        {
            buyButton.onClick.AddListener(BuySelectedBuff);
        }

        if (sellButton != null)
        {
            sellButton.onClick.AddListener(SellSelectedBuff);
        }

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnGoldChanged += HandleGoldChanged;
        }

        isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed) return;

        UnsubscribeSlotList(spawnedShopSlots);

        for (int i = 0; i < buffInventories.Count; i++)
        {
            if (buffInventories[i] != null)
            {
                buffInventories[i].OnSlotClicked -= HandleInventorySlotClicked;
            }
        }

        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(BuySelectedBuff);
        }

        if (sellButton != null)
        {
            sellButton.onClick.RemoveListener(SellSelectedBuff);
        }

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnGoldChanged -= HandleGoldChanged;
        }

        isSubscribed = false;
    }

    private void SubscribeSlotList(List<BuffSlot> slots)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
            {
                slots[i].OnSlotClicked += HandleShopSlotClicked;
            }
        }
    }

    private void UnsubscribeSlotList(List<BuffSlot> slots)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
            {
                slots[i].OnSlotClicked -= HandleShopSlotClicked;
            }
        }
    }

    private void HandleShopSlotClicked(BuffSlot slot)
    {
        if (slot == null || slot.BuffData == null) return;

        SelectedShopBuff = slot.BuffData;
        SelectedInventorySlot = null;

        if (buffInfo != null)
        {
            buffInfo.ShowInfo(SelectedShopBuff);
        }

        SetActionButtons(true, false);
        UpdateBuyButtonState();
    }

    private void HandleInventorySlotClicked(BuffInventory inventorySlot)
    {
        if (inventorySlot == null || inventorySlot.IsEmpty) return;

        SelectedInventorySlot = inventorySlot;
        SelectedShopBuff = null;

        if (buffInfo != null)
        {
            buffInfo.ShowInfo(SelectedInventorySlot.BuffData);
        }

        UpdateSellButtonState();
        SetActionButtons(false, true);
    }

    private BuffInventory FindFirstEmptyInventorySlot()
    {
        for (int i = 0; i < buffInventories.Count; i++)
        {
            if (buffInventories[i] != null && buffInventories[i].IsEmpty)
            {
                return buffInventories[i];
            }
        }

        return null;
    }

    private void HandleGoldChanged(int currentGold)
    {
        RefreshShopSlotsAffordability(currentGold);

        if (SelectedShopBuff == null) return;

        UpdateBuyButtonState();
    }

    private void RefreshShopSlotsAffordability(int currentGold)
    {
        for (int i = 0; i < spawnedShopSlots.Count; i++)
        {
            BuffSlot slot = spawnedShopSlots[i];
            if (slot == null || slot.BuffData == null) continue;

            slot.SetAffordable(currentGold >= slot.BuffData.Cost);
        }
    }

    private void UpdateBuyButtonState()
    {
        if (buyButton == null) return;

        bool hasEmptySlot = FindFirstEmptyInventorySlot() != null;
        bool hasEnoughGold = GameSession.Instance != null && SelectedShopBuff != null && GameSession.Instance.CurrentGold >= SelectedShopBuff.Cost;
        buyButton.interactable = SelectedShopBuff != null && hasEmptySlot && hasEnoughGold;

        if (buyButtonText != null && SelectedShopBuff != null)
        {
            buyButtonText.text = hasEmptySlot
                ? string.Format(BuyCostFormat, SelectedShopBuff.Cost)
                : InventoryFullLabel;
            buyButtonText.color = (hasEnoughGold && hasEmptySlot) ? affordableTextColor : unaffordableTextColor;
        }
    }

    private void UpdateSellButtonState()
    {
        if (sellButtonText == null || SelectedInventorySlot == null || SelectedInventorySlot.BuffData == null) return;

        int refundAmount = Mathf.RoundToInt(SelectedInventorySlot.BuffData.Cost * sellRefundRatio);
        sellButtonText.text = string.Format(SellRefundFormat, refundAmount);
        sellButtonText.color = sellRefundTextColor;
    }

    private void SetActionButtons(bool showBuy, bool showSell)
    {
        if (buyButton != null)
        {
            buyButton.gameObject.SetActive(showBuy);
        }

        if (sellButton != null)
        {
            sellButton.gameObject.SetActive(showSell);
        }
    }

    private void ClearSelectionAndHideUI()
    {
        SelectedShopBuff = null;
        SelectedInventorySlot = null;

        if (buffInfo != null)
        {
            buffInfo.HideInfo();
        }

        SetActionButtons(false, false);
    }
    #endregion
}
