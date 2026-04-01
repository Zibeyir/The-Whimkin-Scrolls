using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

public class CharacterCreationUI : MonoBehaviour
{
    [Header("UI References")]
    public Button leftButton;
    public Button rightButton;
    public Image portraitDisplay;
    public TMP_InputField nameField;
    public Button diceButton;
    public Button confirmButton;
    public Button cancelButton;
    public CharacterImage characterImage;
    [SerializeField] List<Sprite> portraits;

    private int currentIndex = 0;

    private string[] randomNames = {
        "Eldan", "Nyssa", "Thalor", "Krynn", "Maelis",
        "Rovek", "Ylira", "Faelar", "Sorwyn", "Liora"
    };

    void Start()
    {
        UpdatePortrait();
    }

    public void OnLeftPressed()
    {
        currentIndex = (currentIndex - 1 + portraits.Count) % portraits.Count;
        UpdatePortrait();
    }

    public void OnRightPressed()
    {
        currentIndex = (currentIndex + 1) % portraits.Count;
        UpdatePortrait();
    }

    public void UpdatePortrait()
    {
        if (portraits.Count > 0)
            portraitDisplay.sprite = portraits[currentIndex];
    }

    public void OnDicePressed()
    {
        if (nameField != null)
            nameField.text = randomNames[Random.Range(0, randomNames.Length)];
    }

    public void OnConfirmPressed()
    {
        string enteredName = nameField != null ? nameField.text.Trim() : "";

        if (string.IsNullOrEmpty(enteredName))
            enteredName = randomNames[Random.Range(0, randomNames.Length)];

        // --- YENİ SİSTEM: Məlumatları Tək Həqiqət Mənbəyinə yazırıq! ---
        PlayerData data = SaveSystem.Load();
        data.playerName = enteredName;      // Adı yazdıq
        data.characterID = currentIndex;    // Şəklin ID-sini yazdıq
        data.hasSeenIntro = true;           // firstTime = false deməkdir! (Intro bitdi)
        SaveSystem.Save(data);              // Yaddaşa qeyd etdik!
        // ---------------------------------------------------------------
        PlayerPrefs.SetString("CharacterName", enteredName);
        PlayerPrefs.GetInt("CharacterImage", currentIndex);
        Debug.Log("✔ Ad və Xarakter yadda saxlanıldı: " + enteredName);

        if (StartScreenGameManager.Instance != null)
            StartScreenGameManager.Instance.SelectCharacter(currentIndex.ToString());

        if (characterImage != null)
            characterImage.ChangeImage();
    }

    public void OnCancelPressed()
    {
        if (StartScreenGameManager.Instance != null)
            StartScreenGameManager.Instance.SelectCharacter("0");
    }
}