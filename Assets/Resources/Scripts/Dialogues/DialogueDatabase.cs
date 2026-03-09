using UnityEngine;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System;


public class DialogueDatabase : MonoBehaviour
{
    public static Dictionary<string, DialogueRow> Rows = new Dictionary<string, DialogueRow>();

    public static void LoadCSV(TextAsset csvFile)
    {
        Rows.Clear();
        string[] lines = csvFile.text.Split('\n');
        string pattern = @",(?=(?:[^""]*""[^""]*"")*(?![^""]*""))";

        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;

            string[] columns = Regex.Split(lines[i], pattern);

            for (int j = 0; j < columns.Length; j++)
            {
                columns[j] = columns[j].Trim('\"', ' ', '\r');
            }

            DialogueRow row = new DialogueRow();
            row.id = columns[0];
            row.type = (columns[1] == "Choice") ? DialogueType.Choice : DialogueType.Speech;
            row.audioBase = columns[3];

            // 2. Excel-dəki sözü təmizləyib Enum-a çeviririk (Məs: "Point Wink" olur "PointWink")
            string rawAnim = columns[2].Replace(" ", "");
            if (Enum.TryParse(rawAnim, true, out MikaExpression parsedExp))
            {
                row.expression = parsedExp;
            }
            else
            {
                row.expression = MikaExpression.None;
            }

            row.texts[Lang.ES] = columns[4];
            row.texts[Lang.PT] = columns[5];
            row.texts[Lang.CAT] = columns[6];
            row.texts[Lang.EN] = columns[7];

            if (columns.Length > 8) row.nextId1 = columns[8];
            if (columns.Length > 9) row.nextId2 = columns[9];

            Rows[row.id] = row;
        }
        Debug.Log("Dialoq bazası yükləndi! Sətir sayı: " + Rows.Count);
    }
}