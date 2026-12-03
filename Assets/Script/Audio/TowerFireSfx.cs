using UnityEngine;

/// <summary>
/// Sub-script attached to Tower prefabs to play the tower's firing SFX via SoundManager when TowerSystem fires.
/// </summary>
public class TowerFireSfx : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public TowerSystem TargetTower { get; private set; }
    [field: SerializeField] public SoundId FireSfxId { get; private set; } = SoundId.FireArrow;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetTower == null)
        {
            TargetTower = GetComponent<TowerSystem>();
        }
    }

    private void OnEnable()
    {
        if (TargetTower != null)
        {
            TargetTower.OnFired += HandleTowerFired;
        }
    }

    private void OnDisable()
    {
        if (TargetTower != null)
        {
            TargetTower.OnFired -= HandleTowerFired;
        }
    }
    #endregion

    #region Private Methods
    private void HandleTowerFired()
    {
        SoundManager.Instance.PlaySfx(FireSfxId);
    }
    #endregion
}
