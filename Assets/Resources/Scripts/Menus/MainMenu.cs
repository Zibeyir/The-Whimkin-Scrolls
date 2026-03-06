using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] GameObject chooseLanguagePopup, chooseCharacterPopup;


    public void PlayGame()
    {
        if (GameManager.Instance.firstTime)
        {
            chooseLanguagePopup.SetActive(true);
        }
        else
        {
            GameManager.Instance.OpenScene((int)Scenes.MAP);
        }

    }
 

    public void CallChooseCharacter()
    {
        chooseCharacterPopup.SetActive(true);
        chooseLanguagePopup.SetActive(false);
    }
}
