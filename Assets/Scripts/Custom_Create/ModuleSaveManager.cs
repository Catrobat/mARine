using System.IO;
using System.Text;
using UnityEngine;

public static class ModuleSaveManager
{
    private const string DefaultModuleName = "untitled_module";
    private static readonly string ModulesFolderPath = Path.Combine(Application.persistentDataPath, "SavedModules");

    /// <summary>
    /// Returns a filesystem-safe filename stem for a module name, preventing
    /// invalid characters and path traversal segments (e.g. "." or "..").
    /// </summary>
    public static string SanitizeFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return DefaultModuleName;

        char[] invalidChars = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            bool isInvalid = c == '/' || c == '\\' || System.Array.IndexOf(invalidChars, c) >= 0;
            sb.Append(isInvalid ? '_' : c);
        }

        string sanitized = sb.ToString().Trim().Trim('.');
        return string.IsNullOrEmpty(sanitized) ? DefaultModuleName : sanitized;
    }

    public static void SaveModule(string moduleName, string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            Debug.LogWarning($"Cannot save empty JSON for module '{moduleName}'.");
            return;
        }

        string filePath = GetModulePath(moduleName);
        File.WriteAllText(filePath, json);

        Debug.Log($"Module '{moduleName}' saved at: {filePath}");
    }

    public static string LoadModule(string filePath)
    {
        if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            return File.ReadAllText(filePath);

        Debug.LogError("Module file not found: " + filePath);
        return null;
    }

    public static string[] GetAllModulePaths()
    {
        if (!Directory.Exists(ModulesFolderPath))
            Directory.CreateDirectory(ModulesFolderPath);

        return Directory.GetFiles(ModulesFolderPath, "*.json");
    }

    public static string GetModulePath(string moduleName)
    {
        if (!Directory.Exists(ModulesFolderPath))
            Directory.CreateDirectory(ModulesFolderPath);

        string safeName = SanitizeFileName(moduleName);
        return Path.Combine(ModulesFolderPath, safeName + ".json");
    }

    public static bool ModuleExists(string moduleName)
    {
        return File.Exists(GetModulePath(moduleName));
    }
}
