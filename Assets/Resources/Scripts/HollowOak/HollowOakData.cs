using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  HollowOakData.cs
//  HollowOak_Level1.json ilə tam uyğun data class-ları.
// ─────────────────────────────────────────────────────────────

[System.Serializable]
public class HollowOakDatabase
{
    public string minigame;
    public List<HollowOakColorDef> colors;     // Bütün rəng tərifi
    public List<HollowOakRoundDef> rounds;     // 7 raund konfiqurasyonu
}

// Hər rəng üçün tam tərif
[System.Serializable]
public class HollowOakColorDef
{
    public string id;            // "yellow", "blue" ...
    public string displayName;   // "YELLOW", "BLUE" ...
    public string hexColor;      // "#F5C518"
    public string spritePath;    // "The Hollow Oak/Leaves/Yellow"
    public string audioPath;     // "The Hollow Oak/Colors/Yellow.mp3"
}

// Hər raund üçün konfiqurasyon
[System.Serializable]
public class HollowOakRoundDef
{
    public int roundNumber;
    public int sequenceLength;
    public List<string> availableColors;   // Bu raundda aktiv olan rəng id-ləri
    public List<string> newLeafColors;     // Bu raundda yuxarıdan düşən yeni yarpaqlar
}
