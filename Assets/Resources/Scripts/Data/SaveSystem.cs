using UnityEngine;
using System.IO;

[System.Serializable]
public class PlayerData
{
    public string playerName = "Adventurer";
    public int tokens = 0;
    public int unlockedLevel = 1;
    public int selectedLanguage = 0; // 0:ES, 1:PT, 2:CAT, 3:EN
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.7f;
}

public static class SaveSystem
{
    // Bütün səhnələr bu fayla yazacaq və oxuyacaq
    private static string path = Path.Combine(Application.persistentDataPath, "player_save_final.json");

    public static void Save(PlayerData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);
        Debug.Log("Oyun Yadda Saxlanıldı: " + path);
    }

    public static PlayerData Load()
    {
        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<PlayerData>(json);
        }

        // Fayl yoxdursa (oyun ilk dəfə açılırsa), təmiz data qaytarır
        return new PlayerData();
    }
}