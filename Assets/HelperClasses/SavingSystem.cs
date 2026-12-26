using System.IO;
using UnityEngine;

/// <summary>
/// Small JSON save/load helper. All file operations are guarded so corrupt or
/// inaccessible files never crash gameplay.
/// </summary>
public static class SavingSystem
{
    private static string GetPath(string fileName)
    {
        return Path.Combine(Application.persistentDataPath, fileName + ".json");
    }

    public static bool Save<T>(string fileName, T data)
    {
        try
        {
            string path = GetPath(fileName);
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
            Debug.Log($"Saved: {fileName} at {path}");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SavingSystem] Failed to save '{fileName}': {e.Message}");
            return false;
        }
    }

    public static T Load<T>(string fileName)
    {
        string path = GetPath(fileName);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"File not found: {fileName}");
            return default;
        }

        try
        {
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<T>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SavingSystem] Failed to load '{fileName}': {e.Message}");
            return default;
        }
    }

    public static bool Exists(string fileName)
    {
        return File.Exists(GetPath(fileName));
    }

    public static bool Delete(string fileName)
    {
        string path = GetPath(fileName);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"Delete failed. File not found: {fileName}");
            return false;
        }

        try
        {
            File.Delete(path);
            Debug.Log($"Deleted: {fileName}");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SavingSystem] Failed to delete '{fileName}': {e.Message}");
            return false;
        }
    }
}

public class SavingKeys
{
    public const string PLAYER_DATA = "playerData";
}
