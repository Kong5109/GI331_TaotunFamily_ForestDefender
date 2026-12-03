using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime-created Test Ad overlay used as a visual fallback when LevelPlay ads
/// are unavailable in Test Mode (e.g., on Android Emulators or in the Editor).
/// </summary>
public class TestAdOverlay : MonoBehaviour
{
    #region Variables & Properties
    private const int OverlaySortOrder = 9999;
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float MatchWidthOrHeight = 0.5f;
    private const float BannerWidth = 720f;
    private const float BannerHeight = 100f;
    private const float BannerBottomOffset = 18f;
    private const float CardWidth = 760f;
    private const float CardHeight = 420f;
    private const float RewardCountdownSeconds = 3f;
    private const float TitleFontSize = 38f;
    private const float BodyFontSize = 26f;
    private const float BannerFontSize = 24f;
    private const float ButtonFontSize = 26f;
    private const float SkipButtonWidth = 140f;
    private const float SkipButtonHeight = 52f;
    private const float ClaimButtonWidth = 360f;
    private const float ClaimButtonHeight = 76f;
    private const float CardPadding = 32f;

    private static readonly Color BackdropColor = new(0f, 0f, 0f, 0.85f);
    private static readonly Color CardColor = new(0.11f, 0.14f, 0.20f, 1f);
    private static readonly Color BannerColor = new(0.10f, 0.13f, 0.18f, 0.95f);
    private static readonly Color ClaimReadyColor = new(0.18f, 0.55f, 0.30f, 1f);
    private static readonly Color ClaimDisabledColor = new(0.32f, 0.35f, 0.40f, 1f);
    private static readonly Color SkipColor = new(0.45f, 0.18f, 0.18f, 1f);
    private static readonly Color AccentTextColor = new(1f, 0.84f, 0.30f, 1f);

    private GameObject _bannerRoot;
    private GameObject _rewardedRoot;
    private TextMeshProUGUI _countdownText;
    private TextMeshProUGUI _claimButtonText;
    private Button _claimButton;
    private Image _claimButtonImage;

    private bool _isShowingRewarded;
    private float _remainingSeconds;
    private int _rewardAmount;
    private Action _onRewardedCompleted;
    private Action<string> _onRewardedCancelled;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        BuildCanvasAndViews();
    }

    private void Update()
    {
        if (!_isShowingRewarded || _remainingSeconds <= 0f) return;

        _remainingSeconds = Mathf.Max(0f, _remainingSeconds - Time.unscaledDeltaTime);
        RefreshRewardedCountdown();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Shows or hides the bottom-center Test Banner bar.
    /// </summary>
    public void SetBannerVisible(bool visible)
    {
        if (_bannerRoot != null)
        {
            _bannerRoot.SetActive(visible);
        }
    }

    /// <summary>
    /// Displays the simulated Rewarded Ad modal with a countdown before claiming gems.
    /// </summary>
    public void ShowRewarded(int rewardAmount, Action onCompleted, Action<string> onCancelled)
    {
        if (_isShowingRewarded) return;

        _rewardAmount = rewardAmount;
        _onRewardedCompleted = onCompleted;
        _onRewardedCancelled = onCancelled;
        _remainingSeconds = RewardCountdownSeconds;
        _isShowingRewarded = true;

        if (_rewardedRoot != null)
        {
            _rewardedRoot.SetActive(true);
        }

        RefreshRewardedCountdown();
    }
    #endregion

    #region Private Methods
    private void BuildCanvasAndViews()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OverlaySortOrder;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = MatchWidthOrHeight;

        gameObject.AddComponent<GraphicRaycaster>();

        BuildBannerView();
        BuildRewardedView();
    }

    private void BuildBannerView()
    {
        _bannerRoot = CreatePanel("TestBanner", transform, BannerColor);
        RectTransform rect = _bannerRoot.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, BannerBottomOffset);
        rect.sizeDelta = new Vector2(BannerWidth, BannerHeight);

        TextMeshProUGUI label = CreateText(
            "BannerLabel",
            _bannerRoot.transform,
            "[TEST AD] ForestDefender Banner (LevelPlay Test Mode)",
            BannerFontSize,
            AccentTextColor);
        StretchFull(label.rectTransform);

        _bannerRoot.SetActive(false);
    }

    private void BuildRewardedView()
    {
        _rewardedRoot = CreatePanel("TestRewardedBackdrop", transform, BackdropColor);
        StretchFull(_rewardedRoot.GetComponent<RectTransform>());

        GameObject card = CreatePanel("TestRewardedCard", _rewardedRoot.transform, CardColor);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);

        TextMeshProUGUI titleText = CreateText(
            "Title",
            card.transform,
            "TEST REWARDED AD",
            TitleFontSize,
            AccentTextColor);
        titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, -CardPadding);
        titleText.rectTransform.sizeDelta = new Vector2(0f, 60f);

        _countdownText = CreateText(
            "Countdown",
            card.transform,
            string.Empty,
            BodyFontSize,
            Color.white);
        _countdownText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        _countdownText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        _countdownText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _countdownText.rectTransform.anchoredPosition = new Vector2(0f, 20f);
        _countdownText.rectTransform.sizeDelta = new Vector2(-CardPadding * 2f, 90f);

        GameObject claimObj = CreatePanel("ClaimButton", card.transform, ClaimDisabledColor);
        RectTransform claimRect = claimObj.GetComponent<RectTransform>();
        claimRect.anchorMin = new Vector2(0.5f, 0f);
        claimRect.anchorMax = new Vector2(0.5f, 0f);
        claimRect.pivot = new Vector2(0.5f, 0f);
        claimRect.anchoredPosition = new Vector2(0f, CardPadding);
        claimRect.sizeDelta = new Vector2(ClaimButtonWidth, ClaimButtonHeight);

        _claimButtonImage = claimObj.GetComponent<Image>();
        _claimButton = claimObj.AddComponent<Button>();
        _claimButton.onClick.AddListener(HandleClaimClicked);

        _claimButtonText = CreateText("ClaimText", claimObj.transform, string.Empty, ButtonFontSize, Color.white);
        StretchFull(_claimButtonText.rectTransform);

        GameObject skipObj = CreatePanel("SkipButton", card.transform, SkipColor);
        RectTransform skipRect = skipObj.GetComponent<RectTransform>();
        skipRect.anchorMin = new Vector2(1f, 1f);
        skipRect.anchorMax = new Vector2(1f, 1f);
        skipRect.pivot = new Vector2(1f, 1f);
        skipRect.anchoredPosition = new Vector2(-16f, -16f);
        skipRect.sizeDelta = new Vector2(SkipButtonWidth, SkipButtonHeight);

        Button skipButton = skipObj.AddComponent<Button>();
        skipButton.onClick.AddListener(HandleSkipClicked);

        TextMeshProUGUI skipText = CreateText("SkipText", skipObj.transform, "CLOSE", 20f, Color.white);
        StretchFull(skipText.rectTransform);

        _rewardedRoot.SetActive(false);
    }

    private void RefreshRewardedCountdown()
    {
        bool isComplete = _remainingSeconds <= 0f;

        if (_countdownText != null)
        {
            _countdownText.text = isComplete
                ? $"Test ad completed!\nClick below to claim +{_rewardAmount} Gems."
                : $"Simulated Video Ad playing...\nReward ready in {Mathf.CeilToInt(_remainingSeconds)}s";
        }

        if (_claimButton != null)
        {
            _claimButton.interactable = isComplete;
        }

        if (_claimButtonImage != null)
        {
            _claimButtonImage.color = isComplete ? ClaimReadyColor : ClaimDisabledColor;
        }

        if (_claimButtonText != null)
        {
            _claimButtonText.text = isComplete
                ? $"CLAIM +{_rewardAmount} GEMS"
                : $"WAIT ({Mathf.CeilToInt(_remainingSeconds)}s)";
        }
    }

    private void HandleClaimClicked()
    {
        if (!_isShowingRewarded || _remainingSeconds > 0f) return;

        Action completedCallback = _onRewardedCompleted;
        CloseRewardedOverlay();
        completedCallback?.Invoke();
    }

    private void HandleSkipClicked()
    {
        if (!_isShowingRewarded) return;

        if (_remainingSeconds <= 0f)
        {
            HandleClaimClicked();
            return;
        }

        Action<string> cancelledCallback = _onRewardedCancelled;
        CloseRewardedOverlay();
        cancelledCallback?.Invoke("Test ad skipped before completion.");
    }

    private void CloseRewardedOverlay()
    {
        _isShowingRewarded = false;
        _onRewardedCompleted = null;
        _onRewardedCancelled = null;

        if (_rewardedRoot != null)
        {
            _rewardedRoot.SetActive(false);
        }
    }

    private static GameObject CreatePanel(string objectName, Transform parent, Color color)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return obj;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent, string text, float fontSize, Color color)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
    #endregion
}
