using System.IO;
using UnityEngine;
using ZXing;
using ZXing.QrCode;

public static class QRCodeGenerator
{
    private static string InternalExportsFolder =>
        Path.Combine(Application.persistentDataPath, "QRCodeExports");

    /// <summary>
    /// Returns the expected internal QR PNG path for a given module name.
    /// </summary>
    public static string GetQRFilePath(string moduleName)
    {
        string safeName = ModuleSaveManager.SanitizeFileName(moduleName);
        return Path.Combine(InternalExportsFolder, safeName + "_QR.png");
    }

    public static string GenerateAndSaveQRCode(string dataToEncode, string moduleName)
    {
        if (string.IsNullOrEmpty(dataToEncode))
        {
            Debug.LogError("Cannot generate QR code for empty data.");
            return null;
        }

        var qrWriter = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Height = 512,
                Width = 512,
                Margin = 1
            }
        };

        var pixelData = qrWriter.Write(dataToEncode);

        // Convert to Texture2D and immediately release native GPU memory once encoded.
        Texture2D qrTexture = new Texture2D(pixelData.Width, pixelData.Height, TextureFormat.RGBA32, false);
        byte[] pngData;
        try
        {
            qrTexture.LoadRawTextureData(pixelData.Pixels);
            qrTexture.Apply();
            pngData = qrTexture.EncodeToPNG();
        }
        finally
        {
            Object.Destroy(qrTexture);
        }

        if (pngData == null)
        {
            Debug.LogError("Failed to encode QR to PNG.");
            return null;
        }

        string safeName = ModuleSaveManager.SanitizeFileName(moduleName);

        // Save in persistent data path (internal storage, not user accessible)
        if (!Directory.Exists(InternalExportsFolder))
            Directory.CreateDirectory(InternalExportsFolder);

        string internalFilePath = Path.Combine(InternalExportsFolder, safeName + "_QR.png");
        File.WriteAllBytes(internalFilePath, pngData);

        Debug.Log($"Internal QR saved at: {internalFilePath}");

#if UNITY_ANDROID && !UNITY_EDITOR
        // Also save in Downloads folder for user access
        string externalFolder = Path.Combine("/storage/emulated/0/Download", "QRCodeExports");
        if (!Directory.Exists(externalFolder))
            Directory.CreateDirectory(externalFolder);

        string externalFilePath = Path.Combine(externalFolder, safeName + "_QR.png");
        File.WriteAllBytes(externalFilePath, pngData);
        Debug.Log($"External QR saved at: {externalFilePath}");
#endif

        return internalFilePath; // Return internal path for app logic
    }
}
