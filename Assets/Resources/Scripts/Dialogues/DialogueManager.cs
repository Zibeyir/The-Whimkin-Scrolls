using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

[System.Serializable]
public struct ExpressionProfile
{
    public MikaExpression expression;
    public Sprite sprite;
}

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("Ayarlar")]
    public Lang selectedLanguage;
    public TextAsset dialogueCSV;
    string playerNameKey = "CharacterName"; // PlayerPrefs üçün vahid açar

    [Header("Mika Pozaları (Şəkillər)")]
    public Image mikaImage;
    public List<ExpressionProfile> mikaSprites;

    [Header("UI Elementləri")]
    public CanvasGroup dialoguePanel;
    public TextMeshProUGUI mikaText;
    public Button continueButton;

    [Header("Seçim UI (Choices)")]
    public GameObject choicesPanel;
    public Button option1Button;
    public TextMeshProUGUI option1Text;
    public Button option2Button;
    public TextMeshProUGUI option2Text;

    [Header("Audio")]
    public AudioSource audioSource;

    private DialogueRow currentRow;

    private void Awake() => Instance = this;

    private void Start()
    {
        DialogueDatabase.LoadCSV(dialogueCSV);
        continueButton.onClick.AddListener(OnContinuePressed);
        option1Button.onClick.AddListener(() => MakeChoice(1));
        option2Button.onClick.AddListener(() => MakeChoice(2));
        choicesPanel.SetActive(false);
    }

    public void StartDialogue(string startID)
    {
        dialoguePanel.gameObject.SetActive(true);
        dialoguePanel.alpha = 0;
        dialoguePanel.DOFade(1, 0.3f);
        PlayLine(startID);
    }

    private void PlayLine(string rowID)
    {
        if (!DialogueDatabase.Rows.ContainsKey(rowID))
        {
            EndDialogue();
            return;
        }

        currentRow = DialogueDatabase.Rows[rowID];

        // Mikanın şəklini dəyişirik
        if (currentRow.expression != MikaExpression.None)
        {
            ChangeMikaSprite(currentRow.expression);
        }

        // Mətni emal edirik (Adı yerləşdiririk)
        string processedText = ProcessText(currentRow.texts[selectedLanguage]);

        if (currentRow.type == DialogueType.Speech)
        {
            mikaText.text = processedText;
            PlayAudio(currentRow.audioBase);

            // GDD Tələbi: Əgər növbəti sətir SEÇİM-dirsə, "Davam et" düyməsini göstərmə, birbaşa seçimləri aç
            if (!string.IsNullOrEmpty(currentRow.nextId1) &&
                DialogueDatabase.Rows.ContainsKey(currentRow.nextId1) &&
                DialogueDatabase.Rows[currentRow.nextId1].type == DialogueType.Choice)
            {
                continueButton.gameObject.SetActive(false);
                SetupChoicePanel(currentRow.nextId1);
            }
            else
            {
                continueButton.gameObject.SetActive(true);
                choicesPanel.SetActive(false);
            }
        }
        else if (currentRow.type == DialogueType.Choice)
        {
            // Birbaşa seçim çağırılıbsa
            SetupChoicePanel(rowID);
            continueButton.gameObject.SetActive(false);
        }
    }

    private void SetupChoicePanel(string choiceID)
    {
        DialogueRow choiceRow = DialogueDatabase.Rows[choiceID];

        // Seçim mətnini emal edirik (Ad daxil olmaqla)
        string processedChoiceText = ProcessText(choiceRow.texts[selectedLanguage]);

        string[] options = processedChoiceText.Split('|');
        if (options.Length >= 2)
        {
            option1Text.text = options[0].Trim();
            option2Text.text = options[1].Trim();

            currentRow = choiceRow; // Seçimdən sonra hara gedəcəyimizi ChoiceRow-un Target-ləri təyin edəcək
            choicesPanel.SetActive(true);

            // Kiçik animasiya
          
        }
    }

    private string ProcessText(string rawText)
    {
        string name = PlayerPrefs.GetString(playerNameKey, "Adventurer");
        return rawText.Replace("(Player)", name);
    }

    private void ChangeMikaSprite(MikaExpression exp)
    {
        foreach (var profile in mikaSprites)
        {
            if (profile.expression == exp)
            {
                mikaImage.sprite = profile.sprite;
                return;
            }
        }
    }

    private void OnContinuePressed()
    {
        audioSource.Stop();

        if (currentRow == null || string.IsNullOrEmpty(currentRow.nextId1))
            EndDialogue();
        else
            PlayLine(currentRow.nextId1);
    }

    private void MakeChoice(int choiceIndex)
    {
        audioSource.Stop();
        string nextID = (choiceIndex == 1) ? currentRow.nextId1 : currentRow.nextId2;

        PlayLine(nextID);
    }

    private void PlayAudio(string audioBase)
    {
        if (string.IsNullOrEmpty(audioBase)) return;

        string langStr = selectedLanguage.ToString();
        string[] parts = audioBase.Split('-');

        string fileName = parts[0] + "-" + langStr + "-" + parts[1];
        string path = $"Audio/{langStr}/{fileName}";

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
    }

    public void EndDialogue()
    {
        audioSource.Stop();

            GameManager.Instance.Locks[0].SetActive(false);

        PlayerPrefs.SetInt("DialogueFace", 1);
        PlayerPrefs.Save();

        dialoguePanel.DOFade(0, 0.3f).OnComplete(() => dialoguePanel.gameObject.SetActive(false));
    }
}