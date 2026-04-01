using System;
using UnityEngine;

public class ChooseLanguage : MonoBehaviour
{
    public Lang defaultLanguage, currentLanguage;
    public bool TutorialSelectLanguage = false;

    public void SetLanguage(int lang)
    {
        currentLanguage = (Lang)lang;

        // --- YENİ SİSTEM: Dili mərkəzi yaddaşa (SaveSystem) yazırıq ---
        PlayerData data = SaveSystem.Load();
        data.selectedLanguage = lang;
        SaveSystem.Save(data);
        // ---------------------------------------------------------------

        if (TutorialSelectLanguage)
        {
            if (StartScreenGameManager.Instance != null)
            {
                StartScreenGameManager.Instance.SelectLanguage(lang);
            }
        }
        else
        {
            // Əgər Tutorial deyilsə (yəni Settings menyusundansan), 
            // dərhal dili tətbiq etdiyini bildirmək üçün loq yazırıq.
            Debug.Log("Settings menyusundan dil dəyişdirildi: " + currentLanguage);
        }
    }
}