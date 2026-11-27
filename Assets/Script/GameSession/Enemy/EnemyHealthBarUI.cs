using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("References")]
    [field: SerializeField] public Enemy TargetEnemy { get; private set; }
    [field: SerializeField] public Image FillImage { get; private set; }
    [field: SerializeField] public Image ArmorFillImage { get; private set; }
    [field: SerializeField] public TMP_Text HealthText { get; private set; }
    [field: SerializeField] public TMP_Text ArmorText { get; private set; }

    private const float ZeroValue = 0f;
    private const float FullFillAmount = 1f;
    private const string HealthFormat = "{0}";
    private const string ArmorFormat = "{0}";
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
        TargetEnemy.OnArmorChanged += HandleArmorChanged;

        if (TargetEnemy.MaxHP > ZeroValue)
        {
            HandleHealthChanged(TargetEnemy.CurrentHP, TargetEnemy.MaxHP);
            HandleArmorChanged(TargetEnemy.CurrentArmor, TargetEnemy.MaxArmor);
        }
    }

    private void OnDisable()
    {
        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged -= HandleHealthChanged;
            TargetEnemy.OnArmorChanged -= HandleArmorChanged;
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
            HealthText.SetText(HealthFormat, Mathf.CeilToInt(currentHp));
        }
    }

    public void UpdateArmorBar(float currentArmor, float maxArmor)
    {
        bool hasArmor = maxArmor > ZeroValue && currentArmor > ZeroValue;

        if (ArmorFillImage != null)
        {
            if (ArmorFillImage.gameObject.activeSelf != hasArmor)
            {
                ArmorFillImage.gameObject.SetActive(hasArmor);
            }

            if (hasArmor)
            {
                ArmorFillImage.fillAmount = Mathf.Clamp01(currentArmor / maxArmor);
            }
        }

        if (ArmorText != null)
        {
            if (ArmorText.gameObject.activeSelf != hasArmor)
            {
                ArmorText.gameObject.SetActive(hasArmor);
            }

            if (hasArmor)
            {
                ArmorText.SetText(ArmorFormat, Mathf.CeilToInt(currentArmor));
            }
        }
    }
    #endregion

    #region Private Methods
    private void HandleHealthChanged(float currentHp, float maxHp)
    {
        UpdateHealthBar(currentHp, maxHp);
    }

    private void HandleArmorChanged(float currentArmor, float maxArmor)
    {
        UpdateArmorBar(currentArmor, maxArmor);
    }
    #endregion
}
