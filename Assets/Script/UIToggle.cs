using UnityEngine;
using UnityEngine.UI;

public class UIToggle : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Button ToggleButton { get; private set; }
    [field: SerializeField] public GameObject TargetUI { get; private set; }

    public bool IsOpen => TargetUI != null && TargetUI.activeSelf;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (ToggleButton == null)
        {
            ToggleButton = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        if (ToggleButton != null)
        {
            ToggleButton.onClick.AddListener(Toggle);
        }
    }

    private void OnDisable()
    {
        if (ToggleButton != null)
        {
            ToggleButton.onClick.RemoveListener(Toggle);
        }
    }
    #endregion

    #region Public Methods
    public void Toggle()
    {
        if (TargetUI == null) return;

        SetOpen(!TargetUI.activeSelf);
    }

    public void SetOpen(bool isOpen)
    {
        if (TargetUI == null || TargetUI.activeSelf == isOpen) return;

        TargetUI.SetActive(isOpen);
    }
    #endregion
}
