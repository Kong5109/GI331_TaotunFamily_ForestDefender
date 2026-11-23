using UnityEngine;

/// <summary>
/// Fits a full-stretch RectTransform inside the device's Screen.safeArea
/// so landscape mobile UI avoids notches, punch-holes, and rounded screen corners.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    #region Variables & Properties
    private const int MinScreenDimension = 1;

    private RectTransform _rectTransform;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        ApplySafeArea();
    }

    private void Update()
    {
        if (Screen.safeArea != _lastSafeArea ||
            Screen.width != _lastScreenSize.x ||
            Screen.height != _lastScreenSize.y)
        {
            ApplySafeArea();
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Recalculates and applies the normalized safe area anchors to the RectTransform.
    /// </summary>
    public void ApplySafeArea()
    {
        if (_rectTransform == null) return;
        if (Screen.width < MinScreenDimension || Screen.height < MinScreenDimension) return;

        Rect safeArea = Screen.safeArea;
        _lastSafeArea = safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        _rectTransform.anchorMin = anchorMin;
        _rectTransform.anchorMax = anchorMax;
        _rectTransform.offsetMin = Vector2.zero;
        _rectTransform.offsetMax = Vector2.zero;
    }
    #endregion
}
