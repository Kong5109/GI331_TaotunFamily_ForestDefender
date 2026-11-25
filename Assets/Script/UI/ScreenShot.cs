using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ScreenShot : MonoBehaviour
{
    #region Variables & Properties
    private const string DefaultGameName = "Awesome Game";
    private const string DefaultFileExtension = ".png";
    private const string FileNameSeparator = "_";
    private const string TimestampFormat = "yyyyMMdd_HHmmss";

    [field: SerializeField] public string GameName { get; private set; } = DefaultGameName;
    [field: SerializeField] public RawImage ShowImage { get; private set; }
    [field: SerializeField] public GameObject ScreenshotPanel { get; private set; }
    [field: SerializeField] public GameObject CapturePanel { get; private set; }
    [field: SerializeField] public GameObject SaveImagePanel { get; private set; }
    [field: SerializeField] public GameObject[] GameUIObjects { get; private set; }

    private Texture2D _capturedTexture;
    private bool _isCapturing;
    #endregion

    #region Unity Lifecycle Methods
    private void OnDestroy()
    {
        ReleaseCapturedTexture();
    }
    #endregion

    #region Public Methods
    public void CaptureScreenshot()
    {
        if (_isCapturing) return;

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

        string fileName = BuildFileName();
        NativeGallery.SaveImageToGallery(
            _capturedTexture,
            GameName,
            fileName,
            OnGallerySaveCompleted
        );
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
        SetObjectActive(CapturePanel, false);
        SetObjectActive(ScreenshotPanel, false);
        SetObjectActive(SaveImagePanel, false);

        yield return new WaitForEndOfFrame();

        Texture2D captured = ScreenCapture.CaptureScreenshotAsTexture();

        SetGameUIActive(true);
        SetObjectActive(CapturePanel, true);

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

    private string BuildFileName()
    {
        string safeName = string.IsNullOrWhiteSpace(GameName) ? DefaultGameName : GameName;
        string timestamp = DateTime.Now.ToString(TimestampFormat);
        return string.Concat(safeName, FileNameSeparator, timestamp, DefaultFileExtension);
    }
    #endregion
}
