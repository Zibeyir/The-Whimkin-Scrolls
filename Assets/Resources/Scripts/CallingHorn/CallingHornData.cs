using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  CallingHornData.cs
//  JSON-dan oxunan data class-ları.
//  The_Calling_Horn.json ilə tam uyğundur.
// ─────────────────────────────────────────────────────────────

[System.Serializable]
public class CallingHornDatabase
{
    public string minigame;
    public int level;
    public string instructions;
    public List<CallingHornItemData> items;
}

[System.Serializable]
public class CallingHornItemData
{
    public string id;
    public string sentence;
    public string audio;                      // "The Calling Horn/Level1/I am Mika.mp3"
    public List<CallingHornImageData> images;
}

[System.Serializable]
public class CallingHornImageData
{
    public string file;                       // "The Calling Horn/Level1/I am Mika T.png"
    public bool is_correct;
}
