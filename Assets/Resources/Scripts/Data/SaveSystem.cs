using UnityEngine;
using System.IO;
using System.Collections.Generic;

[System.Serializable]
public class PlayerData
{
    // 1. Ayarlar
    public int selectedLanguage = 0; // 0: ES, 1: PT, 2: CAT, 3: EN
    public float musicVolume = 1f;
    public float sfxVolume = 1f;

    // 2. Profil Məlumatları
    public string playerName = "Adventurer";
    public int characterID = 0;
    public int tokens = 0;
    public int level = 1;
    public int xp = 0;
    public List<int> scrollFragments = new List<int>();

    // 3. Oyun Gedişatı (Bools)
    public bool isWorkshopUnlocked = false;
    public bool isOakUnlocked = false;

    // Dialoq yoxlamaları
    public bool hasSeenIntro = false;
    public bool hasSeenOracleIntro = false;
    public bool hasSeenCauldronIntro = false;
    public bool hasWorkshopIntro = false;
    public bool hasSeenHornIntro = false;
    public bool hasSeenScrollIntro = false;
    public bool musicBoxCompleted = false;
    public bool[] callingHornLevelsDone;   // hər level üçün token qazanıldı mı?
    public int callingHornTokens=0;
    public bool hasSeenHollowOakIntro = false;
    // MÖVCUD callingHornTokens-dən sonra əlavə et:
    public int ancientScrollsLevel = 1;          // cari level (1-dən başlayır)
    public bool[] ancientScrollsLevelsDone;           // hər level token qazanıldı mı?

}

public static class SaveSystem
{
    private static string path = Path.Combine(Application.persistentDataPath, "player_save_final42.json");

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
        return new PlayerData(); // İlk dəfədirsə təmiz data
    }
}