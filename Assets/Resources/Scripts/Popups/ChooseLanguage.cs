using System;
using UnityEngine;

public class ChooseLanguage : MonoBehaviour
{
    public Lang defaultLanguage, currentLanguage;
    [SerializeField] MainMenu mainMenu;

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

        if (GameManager.Instance.currentScene == Scenes.START)
        {
            StartScreenGameManager.Instance.SelectLanguage(lang);
            //mainMenu.CallChooseCharacter();
        }
    }
}
