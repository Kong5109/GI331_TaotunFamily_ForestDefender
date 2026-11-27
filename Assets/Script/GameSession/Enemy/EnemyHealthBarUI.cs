using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("References")]
    [field: SerializeField] public Enemy TargetEnemy { get; private set; }
    [field: SerializeField] public Image FillImage { get; private set; }
    [field: SerializeField] public TMP_Text HealthText { get; private set; }

    private const float ZeroValue = 0f;
    private const float FullFillAmount = 1f;
    private const string HealthFormat = "{0}";
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetEnemy == null)
        {
            TargetEnemy = GetComponentInParent<Enemy>();
        }
    }

    private void OnEnable()
    {
        if (TargetEnemy == null) return;

        TargetEnemy.OnHealthChanged += HandleHealthChanged;

        if (TargetEnemy.MaxHP > ZeroValue)
        {
            HandleHealthChanged(TargetEnemy.CurrentHP, TargetEnemy.MaxHP);
        }
    }

    private void OnDisable()
    {
        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged -= HandleHealthChanged;
        }
    }
    #endregion

    #region Public Methods
    public void UpdateHealthBar(float currentHp, float maxHp)
    {
        if (FillImage != null)
        {
            FillImage.fillAmount = maxHp > ZeroValue
                ? Mathf.Clamp01(currentHp / maxHp)
                : FullFillAmount;
        }

        if (HealthText != null)
        {
            HealthText.SetText(HealthFormat, Mathf.CeilToInt(currentHp), Mathf.CeilToInt(maxHp));
        }
    }
    #endregion

    #region Private Methods
    private void HandleHealthChanged(float currentHp, float maxHp)
    {
        UpdateHealthBar(currentHp, maxHp);
    }
    #endregion
}
