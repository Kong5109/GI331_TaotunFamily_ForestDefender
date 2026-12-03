using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays live stats for the currently selected placed tower and updates when global buffs change.
/// </summary>
public class TowerInfoUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("References")]
    [field: SerializeField] public TowerSelectionController SelectionController { get; private set; }
    [field: SerializeField] public GameObject PanelRoot { get; private set; }
    [field: SerializeField] public Image IconImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI NameText { get; private set; }
    [field: SerializeField] public TextMeshProUGUI StatsText { get; private set; }
    [field: SerializeField] public Button CloseButton { get; private set; }

    private const string StatsFormat =
        "DMG: {0:0.#}\nRANGE: {1:0.#}\nRATE: {2:0.##}/s\nCRIT: {3:0.#}% ({4:0.##}x)";

    private TowerSystem _currentTower;
    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (SelectionController == null)
        {
            SelectionController = FindAnyObjectByType<TowerSelectionController>(FindObjectsInactive.Include);
        }

        SetPanelVisible(false);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Refreshes the stat readout from the given TowerSystem.
    /// </summary>
    public void RefreshStats(TowerSystem tower)
    {
        _currentTower = tower;

        if (tower == null)
        {
            SetPanelVisible(false);
            return;
        }

        SetPanelVisible(true);

        if (NameText != null)
        {
            NameText.text = tower.StatData != null ? tower.StatData.TowerName : tower.gameObject.name;
        }

        if (IconImage != null)
        {
            Sprite icon = tower.StatData != null ? tower.StatData.Icon : null;
            IconImage.sprite = icon;
            IconImage.enabled = icon != null;
            IconImage.preserveAspect = true;
        }

        if (StatsText != null)
        {
            StatsText.text = string.Format(
                StatsFormat,
                tower.Damage,
                tower.Range,
                tower.Rate,
                tower.CriRate,
                tower.CriDmg);
        }
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        if (SelectionController != null)
        {
            SelectionController.OnTowerSelected += HandleTowerSelected;
        }

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnBuffStatsChanged += HandleBuffStatsChanged;
        }

        if (CloseButton != null)
        {
            CloseButton.onClick.AddListener(HandleCloseClicked);
        }

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (SelectionController != null)
        {
            SelectionController.OnTowerSelected -= HandleTowerSelected;
        }

        if (GameSession.Instance != null)
        {
            GameSession.Instance.OnBuffStatsChanged -= HandleBuffStatsChanged;
        }

        if (CloseButton != null)
        {
            CloseButton.onClick.RemoveListener(HandleCloseClicked);
        }

        _isSubscribed = false;
    }

    private void SetPanelVisible(bool isVisible)
    {
        if (PanelRoot != null)
        {
            PanelRoot.SetActive(isVisible);
        }
    }

    private void HandleTowerSelected(TowerSystem tower)
    {
        RefreshStats(tower);
    }

    private void HandleBuffStatsChanged()
    {
        if (_currentTower != null)
        {
            RefreshStats(_currentTower);
        }
    }

    private void HandleCloseClicked()
    {
        if (SelectionController != null)
        {
            SelectionController.ClearSelection();
        }
        else
        {
            RefreshStats(null);
        }
    }
    #endregion
}
