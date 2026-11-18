using System;
using UnityEngine;
using UnityEngine.UI;

public class BuffInventory : MonoBehaviour
{
    #region Variables & Properties
    public BuffSO BuffData { get; private set; }
    public bool IsEmpty => BuffData == null;

    public event Action<BuffInventory> OnSlotClicked;

    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Button slotButton;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (IsEmpty)
        {
            Clear();
        }
    }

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
        if (data == null)
        {
            Clear();
            return;
        }

        BuffData = data;

        if (iconImage != null)
        {
            iconImage.sprite = BuffData.Icon;
            iconImage.enabled = BuffData.Icon != null;
        }
    }

    public void Clear()
    {
        BuffData = null;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
        }
    }
    #endregion

    #region Private Methods
    private void HandleSlotClicked()
    {
        if (IsEmpty) return;

        OnSlotClicked?.Invoke(this);
    }
    #endregion
}

