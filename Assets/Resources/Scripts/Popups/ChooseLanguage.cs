using System;
using UnityEngine;

public class ChooseLanguage : MonoBehaviour
{
    public Lang defaultLanguage, currentLanguage;
    public bool TutorialSelectLanguage=false;
    void Start()
    {
        
    }

    void Update()
    {
        
    }

    public void SetLanguage(int lang)
    {
        currentLanguage = (Lang)lang;

        switch (currentLanguage)
        {
            case Lang.ES:
                //TODO configure new lang
                break;

            case Lang.PT:
                //TODO configure new lang
                break;

            case Lang.CAT:
                //TODO configure new lang
                break;
        }
        PlayerPrefs.SetInt("SelectedLanguage", lang);

        if (TutorialSelectLanguage)
        {
            StartScreenGameManager.Instance.SelectLanguage(lang);
            //mainMenu.CallChooseCharacter();
        }
    }
}
