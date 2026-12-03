using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffInfo : MonoBehaviour
{
    #region Variables & Properties
    public BuffSO CurrentBuff { get; private set; }

    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI buffNameText;
    [SerializeField] private GameObject infoHolder;
    [SerializeField] private TextMeshProUGUI infoTextTemplate;

    private const float ZeroValue = 0f;
    private const float FloatEpsilon = 0.0001f;
    private const string PlusSign = "+";
    private const string PercentSuffix = "%";
    private const string NumberFormat = "0.##";

    private const string DamageLabel = "Damage";
    private const string RangeLabel = "Range";
    private const string RateLabel = "Rate";
    private const string CriRateLabel = "Cri Rate";
    private const string CriDmgLabel = "Cri Damage";
    private const string GoldPerSecLabel = "Gold/Sec";

    private readonly List<TextMeshProUGUI> pooledInfoTexts = new();
    private int activeTextCount;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (infoTextTemplate != null && infoTextTemplate.gameObject.scene.IsValid())
        {
            infoTextTemplate.gameObject.SetActive(false);
        }
    }
    #endregion

    #region Public Methods
    public void ShowInfo(BuffSO buffData)
    {
        CurrentBuff = buffData;

        if (CurrentBuff == null)
        {
            HideInfo();
            return;
        }

        gameObject.SetActive(true);

        if (iconImage != null)
        {
            iconImage.sprite = CurrentBuff.Icon;
            iconImage.enabled = CurrentBuff.Icon != null;
        }

        if (buffNameText != null)
        {
            buffNameText.text = CurrentBuff.Name;
        }

        ClearInfoLines();
        PopulateStatLines(CurrentBuff);
    }

    public void HideInfo()
    {
        CurrentBuff = null;
        ClearInfoLines();
        gameObject.SetActive(false);
    }
    #endregion

    #region Private Methods
    private void PopulateStatLines(BuffSO buffData)
    {
        TryAddStatLine(DamageLabel, buffData.Damage, true);
        TryAddStatLine(RangeLabel, buffData.Range, true);
        TryAddStatLine(RateLabel, buffData.Rate, true);
        TryAddStatLine(CriRateLabel, buffData.CriRate, true);
        TryAddStatLine(CriDmgLabel, buffData.CriDmg, true);
        TryAddStatLine(GoldPerSecLabel, buffData.GoldPerSec, false);
    }

    private void TryAddStatLine(string statLabel, float value, bool isPercent)
    {
        if (Mathf.Abs(value) <= FloatEpsilon) return;

        TextMeshProUGUI lineText = GetOrCreateInfoText();
        if (lineText == null) return;

        string sign = value > ZeroValue ? PlusSign : string.Empty;
        string suffix = isPercent ? PercentSuffix : string.Empty;
        lineText.text = $"{statLabel} {sign}{value.ToString(NumberFormat)}{suffix}";
        lineText.gameObject.SetActive(true);
    }

    private TextMeshProUGUI GetOrCreateInfoText()
    {
        if (activeTextCount < pooledInfoTexts.Count)
        {
            return pooledInfoTexts[activeTextCount++];
        }

        if (infoTextTemplate == null || infoHolder == null) return null;

        TextMeshProUGUI newText = Instantiate(infoTextTemplate, infoHolder.transform);
        pooledInfoTexts.Add(newText);
        activeTextCount++;
        return newText;
    }

    private void ClearInfoLines()
    {
        for (int i = 0; i < pooledInfoTexts.Count; i++)
        {
            if (pooledInfoTexts[i] != null)
            {
                pooledInfoTexts[i].gameObject.SetActive(false);
            }
        }

        activeTextCount = 0;
    }
    #endregion
}
