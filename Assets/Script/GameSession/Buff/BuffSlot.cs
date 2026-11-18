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
    #endregion

    #region Private Methods
    private void HandleSlotClicked()
    {
        if (BuffData == null) return;

        OnSlotClicked?.Invoke(this);
    }
    #endregion
}
