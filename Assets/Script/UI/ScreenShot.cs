using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class ScreenShot : MonoBehaviour
{
    #region Variables & Properties
    private const string DefaultGameName = "Awesome Game";
    private const string DefaultFileExtension = ".png";
    private const string FileNameSeparator = "_";
    private const string TimestampFormat = "yyyyMMdd_HHmmss";
    private const int MinTextureDimension = 1;
    private const float PausedTimeScale = 0f;
    private const float NormalTimeScale = 1f;
    private const float CaptureOriginX = 0f;
    private const float CaptureOriginY = 0f;
    private const int CaptureDestX = 0;
    private const int CaptureDestY = 0;

    [field: SerializeField] public string GameName { get; private set; } = DefaultGameName;
    [field: SerializeField] public RawImage ShowImage { get; private set; }
    [field: SerializeField] public GameObject ScreenshotPanel { get; private set; }
    [field: SerializeField] public GameObject CapturePanel { get; private set; }
    [field: SerializeField] public GameObject SaveImagePanel { get; private set; }
    [field: SerializeField] public GameObject CameraModeButton { get; private set; }
    [field: SerializeField] public GameObject[] GameUIObjects { get; private set; }

    private Texture2D _capturedTexture;
    private bool _isCapturing;
    private float _previousTimeScale = NormalTimeScale;
    private bool _isPausedByThis;
    #endregion

    #region Unity Lifecycle Methods
    private void OnDisable()
    {
        ResumeTime();
    }

    private void OnDestroy()
    {
        ResumeTime();
        ReleaseCapturedTexture();
    }
    #endregion

    #region Public Methods
    public void OpenCaptureMode()
    {
        if (_isCapturing) return;

        BeginPause();
        SetGameUIActive(false);
        SetObjectActive(CameraModeButton, false);
        SetObjectActive(ScreenshotPanel, false);
        SetObjectActive(SaveImagePanel, false);
        SetObjectActive(CapturePanel, true);
        EnforcePausedTimeScale();
    }

    public void ExitCaptureMode()
    {
        if (_isCapturing) return;

        SetObjectActive(CapturePanel, false);
        SetObjectActive(ScreenshotPanel, false);
        SetObjectActive(SaveImagePanel, false);
        ReleaseCapturedTexture();
        ResumeTime();
        SetGameUIActive(true);
        SetObjectActive(CameraModeButton, true);
    }

    public void CaptureScreenshot()
    {
        if (_isCapturing) return;

        BeginPause();
        StartCoroutine(CaptureRoutine());
    }

    public void ShareScreenshot()
    {
        if (_capturedTexture == null)
        {
            Debug.LogWarning("[ScreenShot] No captured image available to share.");
            return;
        }

        string fileName = BuildFileName();
        new NativeShare()
            .AddFile(_capturedTexture, fileName)
            .SetSubject(GameName)
            .SetText(GameName)
            .Share();
    }

    public void SaveToGallery()
    {
        if (_capturedTexture == null)
        {
            Debug.LogWarning("[ScreenShot] No captured image available to save.");
            return;
        }

        string albumName = GetSafeGameName();
        string fileName = BuildFileName();

#if UNITY_EDITOR
        SaveToEditorPictures(albumName, fileName);
#else
        NativeGallery.SaveImageToGallery(
            _capturedTexture,
            albumName,
            fileName,
            OnGallerySaveCompleted
        );
#endif
    }

    public void ClosePreview()
    {
        SetObjectActive(ScreenshotPanel, false);
        SetObjectActive(SaveImagePanel, false);
        SetObjectActive(CapturePanel, true);
        ReleaseCapturedTexture();
    }
    #endregion

    #region Private Methods
    private IEnumerator CaptureRoutine()
    {
        _isCapturing = true;

        SetGameUIActive(false);
        SetObjectActive(CameraModeButton, false);
        SetObjectActive(CapturePanel, false);
        SetObjectActive(ScreenshotPanel, false);
        SetObjectActive(SaveImagePanel, false);
        EnforcePausedTimeScale();

        yield return new WaitForEndOfFrame();

        Texture2D captured = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false, false);
        captured.ReadPixels(new Rect(CaptureOriginX, CaptureOriginY, Screen.width, Screen.height), CaptureDestX, CaptureDestY);
        captured.Apply(false, false);

        ApplyCapturedTexture(captured);
        SetObjectActive(ScreenshotPanel, true);

        _isCapturing = false;
    }

    private void ApplyCapturedTexture(Texture2D newTexture)
    {
        ReleaseCapturedTexture();
        _capturedTexture = newTexture;

        if (ShowImage != null)
        {
            ShowImage.texture = _capturedTexture;

            if (_capturedTexture != null &&
                _capturedTexture.height >= MinTextureDimension &&
                ShowImage.TryGetComponent(out AspectRatioFitter fitter))
            {
                fitter.aspectRatio = (float)_capturedTexture.width / _capturedTexture.height;
            }
        }
    }

    private void ReleaseCapturedTexture()
    {
        if (ShowImage != null)
        {
            ShowImage.texture = null;
        }

        if (_capturedTexture != null)
        {
            Destroy(_capturedTexture);
            _capturedTexture = null;
        }
    }

    private void OnGallerySaveCompleted(bool success, string path)
    {
        if (!success)
        {
            Debug.LogWarning("[ScreenShot] Failed to save screenshot to gallery (permission denied or error).");
            return;
        }

        SetObjectActive(SaveImagePanel, true);
    }

    private void SetGameUIActive(bool isActive)
    {
        if (GameUIObjects == null) return;

        for (int i = 0; i < GameUIObjects.Length; i++)
        {
            SetObjectActive(GameUIObjects[i], isActive);
        }
    }

    private static void SetObjectActive(GameObject target, bool isActive)
    {
        if (target == null || target.activeSelf == isActive) return;

        target.SetActive(isActive);
    }

    private string GetSafeGameName()
    {
        return string.IsNullOrWhiteSpace(GameName) ? DefaultGameName : GameName.Trim();
    }

    private string BuildFileName()
    {
        string safeName = GetSafeGameName();
        string timestamp = DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        return string.Concat(safeName, FileNameSeparator, timestamp, DefaultFileExtension);
    }

#if UNITY_EDITOR
    private void SaveToEditorPictures(string albumName, string fileName)
    {
        try
        {
            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Application.persistentDataPath;
            }

            string saveDir = Path.Combine(baseDir, albumName);
            Directory.CreateDirectory(saveDir);

            string fullPath = Path.Combine(saveDir, fileName);
            byte[] pngBytes = _capturedTexture.EncodeToPNG();
            File.WriteAllBytes(fullPath, pngBytes);

            Debug.Log($"[ScreenShot] Saved screenshot to PC: {fullPath}");
            OnGallerySaveCompleted(true, fullPath);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ScreenShot] Failed to save screenshot to PC: {ex.Message}");
            OnGallerySaveCompleted(false, null);
        }
    }
#endif

    private void BeginPause()
    {
        if (_isPausedByThis) return;
        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        _previousTimeScale = Time.timeScale;
        _isPausedByThis = true;
    }

    private void EnforcePausedTimeScale()
    {
        if (!_isPausedByThis) return;
        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        Time.timeScale = PausedTimeScale;
    }

    private void ResumeTime()
    {
        if (!_isPausedByThis) return;

        _isPausedByThis = false;

        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        Time.timeScale = _previousTimeScale;
    }
    #endregion
}
