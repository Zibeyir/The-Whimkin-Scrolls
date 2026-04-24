using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  AncientScrollsData.cs
//  AncientScrolls_Level{N}.json ilə uyğun data class-ları.
// ─────────────────────────────────────────────────────────────

[System.Serializable]
public class AncientScrollsDatabase
{
    public string minigame;
    public int level;
    public List<AncientScrollsStory> stories;
}

[System.Serializable]
public class AncientScrollsStory
{
    public string id;
    public List<AncientScrollsLine> lines;
    public AncientScrollsQuestion question;
}

[System.Serializable]
public class AncientScrollsLine
{
    public string text;
    public string image;   // Resources path, extensionsiz
    public string audio;   // Resources path (.mp3 ilə — kod siler)
}

[System.Serializable]
public class AncientScrollsQuestion
{
    public string text;
    public string image;   // Sual şəkli — Question 1.png kimi
    public string audio;
    public List<AncientScrollsOption> options;
}

[System.Serializable]
public class AncientScrollsOption
{
    public string text;
    public bool is_correct;
}