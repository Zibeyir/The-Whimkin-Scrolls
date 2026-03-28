using UnityEngine;
using System.IO;

[System.Serializable]
public class PlayerData
{
    // Yadda saxlanılacaq məlumatlar
    public string playerName = "Adventurer";
    public int tokens = 0;
    public int currentLevel = 1;
    public int selectedLanguage = 0; // 0: ES, 1: PT, 2: CAT, 3: EN
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.7f;
    public float voVolume = 0.7f;
}

public static class SaveSystem
{
    private static string savePath = Path.Combine(Application.persistentDataPath, "player_save.json");

    public static void SaveGame(PlayerData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log("Oyun Yadda Saxlanıldı: " + savePath);
    }

    public static PlayerData LoadGame()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            return JsonUtility.FromJson<PlayerData>(json);
        }
        else
        {
            return new PlayerData(); // Fayl yoxdursa, default dəyərlərlə yeni data yarat
        }
    }
}