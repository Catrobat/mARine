using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZXing;

public class QRCodeScanner : MonoBehaviour
{
    public RawImage cameraFeedImage;
    public Text feedbackText; // Optional UI text to show status

    [SerializeField] private float scanInterval = 0.2f;

    private WebCamTexture webcamTexture;
    private IBarcodeReader reader;
    private Color32[] pixelBuffer;
    private float nextScanTime;

    private bool isScanning = true;
    private bool isAdjusted = false;

    void Start()
    {
        if (cameraFeedImage == null)
        {
            Debug.LogError("[QRCodeScanner] cameraFeedImage is not assigned.");
            enabled = false;
            return;
        }

        webcamTexture = new WebCamTexture();
        cameraFeedImage.texture = webcamTexture;
        webcamTexture.Play();

        reader = new BarcodeReader();
    }

    void Update()
    {
        if (!isScanning || webcamTexture == null || !webcamTexture.isPlaying)
            return;

        // Wait until webcam is ready
        if (webcamTexture.width < 100 || webcamTexture.height < 100)
            return;

        // Adjust only once after webcam is initialized
        if (!isAdjusted)
        {
            AdjustCameraFeedAspect();
            isAdjusted = true;
        }

        if (!webcamTexture.didUpdateThisFrame || Time.unscaledTime < nextScanTime)
            return;

        nextScanTime = Time.unscaledTime + scanInterval;

        try
        {
            int expectedLength = webcamTexture.width * webcamTexture.height;
            if (pixelBuffer == null || pixelBuffer.Length != expectedLength)
                pixelBuffer = new Color32[expectedLength];

            webcamTexture.GetPixels32(pixelBuffer);
            var result = reader.Decode(pixelBuffer, webcamTexture.width, webcamTexture.height);

            if (result != null)
            {
                isScanning = false;

                string moduleJson = result.Text;
                Debug.Log("QR Code Scanned: " + moduleJson);

                EnvironmentData importedData = JsonUtility.FromJson<EnvironmentData>(moduleJson);

                if (importedData != null && !string.IsNullOrEmpty(importedData.environmentName))
                {
                    SetFeedback($"Scanned: {importedData.environmentName}");

                    string moduleName = importedData.environmentName;
                    string jsonPath = ModuleSaveManager.GetModulePath(moduleName);

                    string json = JsonUtility.ToJson(importedData, true);
                    File.WriteAllText(jsonPath, json);

                    PlayerPrefs.SetString(moduleName, json);
                    PlayerPrefs.SetString("SelectedModulePath", jsonPath);
                    PlayerPrefs.Save();

                    Debug.Log($"Module '{moduleName}' imported and saved at: {jsonPath}");
                    Invoke(nameof(ReturnToStart), 2f);
                }
                else
                {
                    SetFeedback("Failed to parse module.");
                    isScanning = true;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("QR scan error: " + ex.Message);
        }
    }

    void AdjustCameraFeedAspect()
    {
        if (cameraFeedImage == null || webcamTexture == null) return;

        RectTransform rt = cameraFeedImage.GetComponent<RectTransform>();
        if (rt == null || rt.parent == null) return;

        RectTransform parentRT = rt.parent.GetComponent<RectTransform>();
        if (parentRT == null) return;

        float parentW = parentRT.rect.width;
        float parentH = parentRT.rect.height;
        if (parentW <= 0f || parentH <= 0f) return;

        float videoRatio = (float)webcamTexture.width / webcamTexture.height;
        float parentRatio = parentW / parentH;

        if (videoRatio > parentRatio)
        {
            // Wider: full width, adjust height
            rt.sizeDelta = new Vector2(parentW, parentW / videoRatio);
        }
        else
        {
            // Taller: full height, adjust width
            rt.sizeDelta = new Vector2(parentH * videoRatio, parentH);
        }
    }

    private void SetFeedback(string message)
    {
        if (feedbackText != null)
            feedbackText.text = message;
    }

    private void StopCamera(bool destroyTexture)
    {
        if (webcamTexture == null) return;

        if (webcamTexture.isPlaying)
            webcamTexture.Stop();

        if (destroyTexture)
        {
            Destroy(webcamTexture);
            webcamTexture = null;
        }
    }

    void OnDestroy()
    {
        CancelInvoke(nameof(ReturnToStart));
        StopCamera(destroyTexture: true);
    }

    public void ReturnToStart()
    {
        StopCamera(destroyTexture: false);
        SceneManager.LoadScene("StartScreenScene");
    }
}
