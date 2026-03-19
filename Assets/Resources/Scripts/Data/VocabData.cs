using System.Collections.Generic;

// Oyunun 3 m?rh?l?sini t?yin edirik
public enum GameRound
{
    Round1_Learn,    // Öyr?nm? (??kil görünür, s?s g?lir)
    Round2_Native,   // T?rcüm? (?ngilisc? söz görünür, öz dilini seçir)
    Round3_English   // ?ngilisc? (Öz dilind? söz görünür, ?ngilisc?ni seçir)
}

[System.Serializable]
public class VocabCard
{
    public string id;
    public string en;
    public string es;
    public string pt;
    public string ca;
    public string audioPath;
    public string imagePath;
}

[System.Serializable]
public class LevelData
{
    public int level;
    public string category;
    public List<string> supported_languages;
    public List<VocabCard> cards;
}