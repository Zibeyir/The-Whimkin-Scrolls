using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("Ayarlar")]
    public Lang selectedLanguage;
    public TextAsset dialogueCSV;
    private string playerNameKey = "CharacterName";

    [Header("Mika Pozaları (UI)")]
    public Image mikaImage;
    public List<ExpressionProfile> mikaSprites;

    [Header("UI Elementləri")]
    public CanvasGroup dialoguePanel; // Əsas ana panel (Görünmə/İtmə animasiyası üçün)
    public GameObject mikaPanel;      // YENİ: Sırf Mikanın yazısı və arxa planı olan qutu
    public TextMeshProUGUI mikaText;
    public Button continueButton;

    [Header("Seçim UI (Choices)")]
    public GameObject choicesPanel;   // Sırf seçimlər olan qutu
    public Button option1Button;
    public TextMeshProUGUI option1Text;
    public Button option2Button;
    public TextMeshProUGUI option2Text;

    [Header("Audio & Musiqi")]
    public AudioSource audioSource;
    public AudioSource backgroundMusic;
    public float duckedVolume = 0.2f;
    private float originalBGMVolume;

    // Minioyunlar üçün dialoqun bitdiyini xəbər verən Event
    public System.Action OnDialogueEnded;

    public DialogueRow currentRow;
    private Coroutine subtitleCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        DialogueDatabase.LoadCSV(dialogueCSV);
    }

    private void Start()
    {
        continueButton.onClick.AddListener(OnContinuePressed);
        option1Button.onClick.AddListener(() => MakeChoice(1));
        option2Button.onClick.AddListener(() => MakeChoice(2));

        choicesPanel.SetActive(false);
        if (backgroundMusic != null) originalBGMVolume = backgroundMusic.volume;
    }

    public void StartDialogue(string startID, DialogueKey dKey = DialogueKey.None)
    {
        // Yaddaşı yükləyirik
        PlayerData currentData = SaveSystem.Load();

        // 1. Əgər bu dialoq xüsusi bir açara bağlıdırsa (məs: OracleStart)
        if (dKey == DialogueKey.OracleStart)
        {
            if (currentData.hasSeenOracleIntro) // Əgər əvvəl görübsə  BoilingStart
            {
                OnDialogueEnded?.Invoke(); // Dialoqu heç açma, dərhal bitir!
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenOracleIntro = true; // İlk dəfədirsə yaddaşa yaz
                SaveSystem.Save(currentData);
            }
        }
        else if (dKey == DialogueKey.WorkshopStart)
        {
            if (currentData.hasSeenIntro)
            {
                OnDialogueEnded?.Invoke();
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenIntro = true;
                SaveSystem.Save(currentData);
            }
        }
        else if (dKey == DialogueKey.BoilingStart)
        {
            // Artıq hasSeenIntro yox, hasSeenCauldronIntro yoxlayırıq
            if (currentData.hasSeenCauldronIntro)
            {
                OnDialogueEnded?.Invoke();
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenCauldronIntro = true;
                SaveSystem.Save(currentData);
            }
        }
        else if (dKey == DialogueKey.HornStart) // <--- YENİ BLOK
        {
            if (currentData.hasSeenHornIntro)
            {
                OnDialogueEnded?.Invoke();
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenHornIntro = true;
                SaveSystem.Save(currentData);
            }
        }
        else if (dKey == DialogueKey.ScrollStart)
        {
            if (currentData.hasSeenScrollIntro)
            {
                OnDialogueEnded?.Invoke();
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenScrollIntro = true;
                SaveSystem.Save(currentData);
            }
        }
        else if (dKey == DialogueKey.HollowOakStart)
        {
            if (currentData.hasSeenHollowOakIntro) {
                OnDialogueEnded?.Invoke();
                OnDialogueEnded = null;
                return;
            }
            else
            {
                currentData.hasSeenHollowOakIntro = true; 
                SaveSystem.Save(currentData);
            }
        }
        // Dil seçimini də PlayerData-dan oxuyuruq
        selectedLanguage = (Lang)currentData.selectedLanguage;

        dialoguePanel.gameObject.SetActive(true);
        dialoguePanel.alpha = 0;
        dialoguePanel.DOFade(1, 0.3f);
        PlayLine(startID);
    }

    private void PlayLine(string rowID)
    {
        // Əgər yeni sətir başlayırsa, köhnə coroutine-i dərhal dayandırırıq
        if (subtitleCoroutine != null) StopCoroutine(subtitleCoroutine);
        audioSource.Stop();

        if (!DialogueDatabase.Rows.ContainsKey(rowID))
        {
            EndDialogue();
            return;
        }

        currentRow = DialogueDatabase.Rows[rowID];

        if (currentRow.expression != MikaExpression.None)
            ChangeMikaSprite(currentRow.expression);

        if (currentRow.type == DialogueType.Speech)
        {
            // CASSANDRA-NIN QAYDASI: Mika danışanda Mika Panelini aç, Seçimləri gizlət!
            if (mikaPanel != null) mikaPanel.SetActive(true);
            choicesPanel.SetActive(false);

            PlayAudio(currentRow.audioBase);
            subtitleCoroutine = StartCoroutine(DisplaySyncedText(currentRow.texts[selectedLanguage]));

            continueButton.gameObject.SetActive(true);
        }
        else if (currentRow.type == DialogueType.Choice)
        {
            // CASSANDRA-NIN QAYDASI: Seçim gələndə Mika Panelini TAMAMİLƏ GİZLƏT!
            if (mikaPanel != null) mikaPanel.SetActive(false);
            choicesPanel.SetActive(true);

            SetupChoicePanel(rowID);
            continueButton.gameObject.SetActive(false);
        }
    }

    private IEnumerator DisplaySyncedText(string rawText)
    {
        string processedText = ProcessText(rawText);
        string[] segments = processedText.Split('^');

        if (backgroundMusic != null) backgroundMusic.DOFade(duckedVolume, 0.5f);

        bool hasAudio = audioSource.clip != null;
        if (hasAudio) yield return null;

        float fallbackTimer = 0f;

        foreach (string seg in segments)
        {
            Match match = Regex.Match(seg, @"\[(\d+\.?\d*)\]\s*(.*)");

            if (match.Success)
            {
                float startTime = float.Parse(match.Groups[1].Value);
                string cleanText = match.Groups[2].Value.Trim();

                if (hasAudio && audioSource.isPlaying)
                {
                    yield return new WaitUntil(() => audioSource.time >= startTime || !audioSource.isPlaying);
                }
                else if (!hasAudio)
                {
                    float waitTime = startTime - fallbackTimer;
                    if (waitTime > 0) yield return new WaitForSeconds(waitTime);
                    fallbackTimer = startTime;
                }

                mikaText.DOFade(0, 0.1f).OnComplete(() => {
                    mikaText.text = cleanText;
                    mikaText.DOFade(1, 0.1f);
                });
            }
            else
            {
                mikaText.text = seg.Trim();
            }
        }

        // Mika sözünü bitirdi, oyunçu davam etmək üçün düyməyə basmalıdır
        continueButton.gameObject.SetActive(true);
    }

    private void SetupChoicePanel(string choiceID)
    {
        DialogueRow choiceRow = DialogueDatabase.Rows[choiceID];
        string processedChoiceText = ProcessText(choiceRow.texts[selectedLanguage]);
        string[] options = processedChoiceText.Split('|');

        if (options.Length >= 2)
        {
            // CASSANDRA-NIN TƏLƏBİ: Seçimlərin əvvəlinə Diamond (♦) əlavə edildi
            option1Text.text = "♦ " + options[0].Trim();
            option2Text.text = "♦ " + options[1].Trim();

            currentRow = choiceRow;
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
        StopAudioAndSubtitles();
        if (currentRow == null || string.IsNullOrEmpty(currentRow.nextId1))
            EndDialogue();
        else
            PlayLine(currentRow.nextId1);
    }

    private void MakeChoice(int choiceIndex)
    {
        StopAudioAndSubtitles();
        choicesPanel.SetActive(false);
        string nextID = (choiceIndex == 1) ? currentRow.nextId1 : currentRow.nextId2;
        PlayLine(nextID);
    }

    private void PlayAudio(string audioBase)
    {
        if (string.IsNullOrEmpty(audioBase)) return;

        string langStr = selectedLanguage.ToString();
        string[] parts = audioBase.Split('-');

        if (parts.Length < 2) return;

        string fileName = parts[0] + "-" + langStr + "-" + parts[1];
        string path = $"Audio/{langStr}/{fileName}";

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
    }

    private void StopAudioAndSubtitles()
    {
        if (subtitleCoroutine != null) StopCoroutine(subtitleCoroutine);
        audioSource.Stop();
    }

    public void EndDialogue()
    {
        StopAudioAndSubtitles();

        if (backgroundMusic != null) backgroundMusic.DOFade(originalBGMVolume, 0.5f);

        OnDialogueEnded?.Invoke();
        OnDialogueEnded = null;

        if (GameManager.Instance != null && GameManager.Instance.Locks.Count > 0)
            GameManager.Instance.Locks[0].SetActive(false);
        if(LampyMap.Instance != null)
            LampyMap.Instance.FlyToPoint(1); // Mika ilə görüşdən sonra Lampy Mika-nın yanına uçsun
        PlayerPrefs.SetInt("DialogueFace", 1);
        PlayerPrefs.Save();

        dialoguePanel.DOFade(0, 0.3f).OnComplete(() => dialoguePanel.gameObject.SetActive(false));
    }
}

// Mika ifadələri üçün struct
[System.Serializable]
public struct ExpressionProfile
{
    public MikaExpression expression;
    public Sprite sprite;
}