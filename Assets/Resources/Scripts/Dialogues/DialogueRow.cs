using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DialogueRow
{
    public string id;
    public DialogueType type;
    public MikaExpression expression; // Artıq string deyil, Enum-dur
    public string audioBase;
    public Dictionary<Lang, string> texts = new Dictionary<Lang, string>();
    public string nextId1;
    public string nextId2;
}
