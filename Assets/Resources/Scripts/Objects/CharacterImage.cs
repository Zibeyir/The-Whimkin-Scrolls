using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CharacterImage : MonoBehaviour
{
    [SerializeField] List<Sprite> portraits;
    [SerializeField] Image portraitDisplay;
    [SerializeField] Image portraitDisplay2;
    [SerializeField] Image portraitDisplayDialogue;

    private void Start()
    {
        ChangeImage();
    }
    public void ChangeImage()
    {
        portraitDisplay.sprite = portraits[PlayerPrefs.GetInt("CharacterImage", 0)]; // Başlangıçta ilk portreyi göster
        portraitDisplay2.sprite = portraits[PlayerPrefs.GetInt("CharacterImage", 0)]; // Başlangıçta ilk portreyi göster
        portraitDisplayDialogue.sprite = portraits[PlayerPrefs.GetInt("CharacterImage", 0)]; // Başlangıçta ilk portreyi göster

    }

}
