using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

// İnspektorda Enum ilə Sprite-ı birləşdirəcək struktur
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

    [Header("Mika Pozaları (Şəkillər)")]
    public Image mikaImage; // Mikanın ekrandakı şəkli (UI Image)
    public List<ExpressionProfile> mikaSprites; // İnspektorda dolduracağın siyahı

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

        // Mikanın şəklini Enum-a görə dəyişirik
        if (currentRow.expression != MikaExpression.None)
        {
            ChangeMikaSprite(currentRow.expression);
        }

        string localizedText = currentRow.texts[selectedLanguage];
        string playerName = PlayerPrefs.GetString("CharacterName", "Adventurer");

        // 2. Mətndəki (Player) sözünü real adla əvəz edirik
        localizedText = localizedText.Replace("(Player)", playerName);
        if (currentRow.type == DialogueType.Speech)
        {
            mikaText.text = localizedText;
            PlayAudio(currentRow.audioBase);

            // BAXIŞ: Əgər növbəti ID bir SEÇİM-dirsə, onu dərhal göstər
            if (!string.IsNullOrEmpty(currentRow.nextId1) &&
                DialogueDatabase.Rows.ContainsKey(currentRow.nextId1) &&
                DialogueDatabase.Rows[currentRow.nextId1].type == DialogueType.Choice)
            {
                // Sual və Seçim birdir: "Davam et" düyməsini gizlət, Seçim panelini aç
                continueButton.gameObject.SetActive(false);
                SetupChoicePanel(currentRow.nextId1);
            }
            else
            {
                // Normal danışıq: "Davam et" düyməsini aç, Seçimləri bağla
                continueButton.gameObject.SetActive(true);
                choicesPanel.SetActive(false);
            }
        }
        else if (currentRow.type == DialogueType.Choice)
        {
            string[] options = localizedText.Split('|');
            if (options.Length >= 2)
            {
                option1Text.text = options[0].Trim().Replace("(Player)", playerName);
                option2Text.text = options[1].Trim().Replace("(Player)", playerName);
            }
            // Əgər kimsə səhvən birbaşa Choice ID-sini çağırsa, yenə də paneli qursun
            SetupChoicePanel(rowID);
            continueButton.gameObject.SetActive(false);
        }
    }

    // Seçimləri Excel-dən oxuyub düymələrə yazan köməkçi funksiya
    private void SetupChoicePanel(string choiceID)
    {
        DialogueRow choiceRow = DialogueDatabase.Rows[choiceID];
        string choiceText = choiceRow.texts[selectedLanguage];

        string rawChoiceText = choiceRow.texts[selectedLanguage];
        string processedChoiceText = ProcessText(rawChoiceText);
        string[] options = choiceText.Split('|');
        if (options.Length >= 2)
        {
            option1Text.text = options[0].Trim();
            option2Text.text = options[1].Trim();

            // Seçimdən sonra hara gedəcəyimizi cari sətir kimi yadda saxlayırıq
            // Beləcə MakeChoice funksiyası ChoiceRow-un Target1/Target2-sini istifadə edəcək
            currentRow = choiceRow;

            choicesPanel.SetActive(true);
            // DOTween ilə kiçik bir effekt (opsional)
            //choicesPanel.GetComponent<CanvasGroup>().alpha = 0;
            //choicesPanel.GetComponent<CanvasGroup>().DOFade(1, 0.4f);
        }
    }

    // Şəkli tapan və dəyişən köməkçi funksiya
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
    private string ProcessText(string rawText)
    {
        string playerName = PlayerPrefs.GetString("CharacterName", "Adventurer");
        return rawText.Replace("(Player)", playerName);
    }

    private void OnContinuePressed()
    {
        audioSource.Stop();

        if (string.IsNullOrEmpty(currentRow.nextId1)) 
            EndDialogue();
        else PlayLine(currentRow.nextId1);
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

        // Əgər Excel-də audioBase "WM-1" yazılıbsa, biz onu "WM-ES-1" formatına salırıq:
        string[] parts = audioBase.Split('-'); // "WM" və "1" olaraq ikiyə bölür
        string fileName = parts[0] + "-" + langStr + "-" + parts[1];

        string path = $"Audio/{langStr}/{fileName}";

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
        else
        {
            Debug.LogWarning("Səs tapılmadı: " + path);
        }
    }

    public void EndDialogue()
    {
        audioSource.Stop();
        GameManager.Instance.Locks[0].SetActive(false); // Məsələn, dialoq bitəndə ilk lock-u açırıq
        PlayerPrefs.SetInt("DialogueFace", 1); // Məsələn, bu flag-i set edirik ki, oyun bilsin intro dialoqunun artıq göstərildiyini
        dialoguePanel.DOFade(0, 0.3f).OnComplete(() => dialoguePanel.gameObject.SetActive(false));
    }
}