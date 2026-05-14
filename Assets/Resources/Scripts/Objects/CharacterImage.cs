using DG.Tweening;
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
        PlayerData data = SaveSystem.Load();

        if(portraitDisplay!=null) portraitDisplay.sprite = portraits[data.characterID]; // Başlangıçta ilk portreyi göster
        if (portraitDisplay2 != null) portraitDisplay2.sprite = portraits[data.characterID]; // Başlangıçta ilk portreyi göster
        if (portraitDisplayDialogue != null) portraitDisplayDialogue.sprite = portraits[data.characterID];  // Başlangıçta ilk portreyi göster

    }
  
}
