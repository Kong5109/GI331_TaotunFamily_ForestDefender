using UnityEngine;

/// <summary>
/// Shows or hides a notification badge when the player has enough Gems for any tower upgrade.
/// </summary>
public class TowerUpgradeBadgeUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public GameObject BadgeVisual { get; private set; }
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
        saveController.OnGemChanged += HandleGemChanged;
        saveController.OnTowerLevelChanged += HandleTowerLevelChanged;
        saveController.OnDataCleared += HandleDataCleared;
        RefreshBadge();
    }

    private void OnDisable()
    {
        if (!PlayerSaveDataController.HasInstance) return;

        PlayerSaveDataController saveController = PlayerSaveDataController.Instance;
        saveController.OnGemChanged -= HandleGemChanged;
        saveController.OnTowerLevelChanged -= HandleTowerLevelChanged;
        saveController.OnDataCleared -= HandleDataCleared;
    }
    #endregion

    #region Public Methods
    public void RefreshBadge()
    {
        if (BadgeVisual == null) return;

        bool canUpgradeAny = PlayerSaveDataController.Instance.HasAnyAffordableUpgrade();
        BadgeVisual.SetActive(canUpgradeAny);
    }
    #endregion

    #region Private Methods
    private void HandleGemChanged(int _)
    {
        RefreshBadge();
    }

    private void HandleTowerLevelChanged(string _, int __)
    {
        RefreshBadge();
    }

    private void HandleDataCleared()
    {
        RefreshBadge();
    }
    #endregion
}
