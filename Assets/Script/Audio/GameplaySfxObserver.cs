using UnityEngine;

/// <summary>
/// Observer sub-script that listens to gameplay, shop, and meta-upgrade events and triggers SFX via SoundManager.
/// </summary>
public class GameplaySfxObserver : MonoBehaviour
{
    #region Variables & Properties
    private TowerPlacement _towerPlacement;
    private BuffShopUI _buffShopUI;
    private PlayerSaveDataController _saveController;
    private IAPManager _iapManager;
    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        _towerPlacement = FindAnyObjectByType<TowerPlacement>(FindObjectsInactive.Include);
        if (_towerPlacement != null)
        {
            _towerPlacement.OnTowerPlaced += HandleTowerPlaced;
        }

        _buffShopUI = FindAnyObjectByType<BuffShopUI>(FindObjectsInactive.Include);
        if (_buffShopUI != null)
        {
            _buffShopUI.OnBuffPurchased += HandleBuffPurchased;
        }

        _saveController = PlayerSaveDataController.Instance;
        if (_saveController != null)
        {
            _saveController.OnTowerUpgraded += HandleTowerUpgraded;
        }

        _iapManager = IAPManager.Instance;
        if (_iapManager != null)
        {
            _iapManager.OnProductPurchased += HandleProductPurchased;
        }

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (_towerPlacement != null)
        {
            _towerPlacement.OnTowerPlaced -= HandleTowerPlaced;
            _towerPlacement = null;
        }

        if (_buffShopUI != null)
        {
            _buffShopUI.OnBuffPurchased -= HandleBuffPurchased;
            _buffShopUI = null;
        }

        if (_saveController != null && PlayerSaveDataController.HasInstance)
        {
            _saveController.OnTowerUpgraded -= HandleTowerUpgraded;
        }
        _saveController = null;

        if (_iapManager != null && IAPManager.HasInstance)
        {
            _iapManager.OnProductPurchased -= HandleProductPurchased;
        }
        _iapManager = null;

        _isSubscribed = false;
    }

    private void HandleTowerPlaced(TowerSO tower, int level)
    {
        SoundManager.Instance.PlaySfx(SoundId.TowerDrop);
    }

    private void HandleBuffPurchased(BuffSO buff)
    {
        SoundManager.Instance.PlaySfx(SoundId.UiBuy);
    }

    private void HandleTowerUpgraded(string towerId, int newLevel, int gemSpent)
    {
        SoundManager.Instance.PlaySfx(SoundId.UiUpgradeClick);
    }

    private void HandleProductPurchased(string productId)
    {
        SoundManager.Instance.PlaySfx(SoundId.UiBuy);
    }
    #endregion
}
