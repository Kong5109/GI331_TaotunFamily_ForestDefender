using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffSlot : MonoBehaviour
{
    #region Variables & Properties
    public BuffSO BuffData { get; private set; }

    public event Action<BuffSlot> OnSlotClicked;

    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Button slotButton;

    [Header("Affordability Colors")]
    [SerializeField] private Color affordableCostColor = new Color(1f, 0.84f, 0.15f, 1f);
    [SerializeField] private Color unaffordableCostColor = new Color(1f, 0.28f, 0.28f, 1f);
    [SerializeField] private Color affordableIconColor = Color.white;
    [SerializeField] private Color unaffordableIconColor = new Color(0.5f, 0.5f, 0.5f, 0.65f);
    [SerializeField] private Color affordableNameColor = Color.white;
    [SerializeField] private Color unaffordableNameColor = new Color(0.65f, 0.65f, 0.65f, 0.8f);
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        if (slotButton != null)
        {
            slotButton.onClick.AddListener(HandleSlotClicked);
        }
    }

    private void OnDisable()
    {
        if (slotButton != null)
        {
            slotButton.onClick.RemoveListener(HandleSlotClicked);
        }
    }
    #endregion

    #region Public Methods
    public void SetData(BuffSO data)
    {
        BuffData = data;

        if (BuffData == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        if (iconImage != null)
        {
            iconImage.sprite = BuffData.Icon;
            iconImage.enabled = BuffData.Icon != null;
        }

        if (nameText != null)
        {
            nameText.text = BuffData.Name;
        }

        if (costText != null)
        {
            costText.text = BuffData.Cost.ToString();
        }
    }

    public void SetInteractable(bool isInteractable)
    {
        if (slotButton != null)
        {
            slotButton.interactable = isInteractable;
        }
    }

    public void SetAffordable(bool isAffordable)
    {
        if (costText != null)
        {
            costText.color = isAffordable ? affordableCostColor : unaffordableCostColor;
        }

        if (iconImage != null)
        {
            iconImage.color = isAffordable ? affordableIconColor : unaffordableIconColor;
        }

        if (nameText != null)
        {
            nameText.color = isAffordable ? affordableNameColor : unaffordableNameColor;
        }
    }
    #endregion

    #region Private Methods
    private void HandleSlotClicked()
    {
        if (BuffData == null) return;

        OnSlotClicked?.Invoke(this);
    }
    #endregion
}
