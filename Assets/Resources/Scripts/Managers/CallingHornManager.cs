using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using HuggingFace.API;
using DG.Tweening;
using UnityEngine.SceneManagement;
using UnityEngine.Android;

// ==========================================
// JSON DATA KLASSLARI
// ==========================================
[System.Serializable]
public class CallingHornLevelData
{
    public string minigame;
    public int level;
    public string instructions;
    public List<PhraseItem> items;
}

[System.Serializable]
public class PhraseItem
{
    public string id;
    public string sentence;
    public string audio;
    public List<ImageOption> images;
}

[System.Serializable]
public class ImageOption
{
    public string file;
    public bool is_correct;
}

// ==========================================
// ƏSAS MENECER SKRİPTİ
// ==========================================
public class CallingHornManager2 : MonoBehaviour
{
    [Header("Level Data")]
    public TextAsset jsonFile;
    private CallingHornLevelData levelData;
    private int currentRound = 0;
    public PhraseItem currentItem;
    private PlayerData gameData;

    [Header("UI Elements")]
    public Button speakButton;
    public TextMeshProUGUI speakButtonText;
    public TextMeshProUGUI statusText;
    public CanvasGroup blurOverlay;

    [Header("Token Sequence UI")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;

    [Header("Step 2 Images")]
    public Transform imagesContainer;
    public Button[] optionButtons;
    public Image[] optionImages;

    [Header("Lampy Hint System")] // YENİ: GDD [cite: 295]
    public Button lampyButton;
    private int hintsUsed = 0;
    private int maxHints = 3;

    [Header("Audio & Animation")]
    public AudioSource mainAudioSource;
    public AudioClip tryAgainSound;
    public AudioClip correctFanfare;
    public AudioClip incorrectCorrection;
    public GameObject[] waveAnimations;
    public Animator lampyAnimator;

    [Header("Token Audio")]
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;

    [Header("Voice Recognition")]
    private AudioClip recordedClip;
    private byte[] audioBytes;
    private bool isRecording;
    private bool isOfflineMode;

    private AudioClip currentHornAudio;
    private Sprite currentCorrectSprite;

    void Awake()
    {
        gameData = SaveSystem.Load();
    }

    void Start()
    {
        LoadJsonData();
        CheckConnectionAndMic();
        SetupSpeakButtonEvents();

        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }

        // UI Başlanğıc vəziyyəti
        imagesContainer.gameObject.SetActive(false);
        tokenSign.SetActive(false);
        if (blurOverlay != null)
        {
            blurOverlay.alpha = 0;
            blurOverlay.gameObject.SetActive(false);
        }

        if (tokenCollectButton != null)
            tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // YENİ: Lampy Hint düyməsini aktivləşdiririk
        if (lampyButton != null)
            lampyButton.onClick.AddListener(UseLampyHint);

        currentRound = 0;
        hintsUsed = 0; // Hər oyunda 2 kömək haqqı

        // --- DİALOQ SİSTEMİ İNTEQRASİYASI ---
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnIntroFinished;
            DialogueManager.Instance.StartDialogue("CH_1", DialogueKey.HornStart);
        }
        else
        {
            StartRound();
        }
    }

    private void OnIntroFinished()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.OnDialogueEnded -= OnIntroFinished;

        StartRound();
    }

    private void LoadJsonData()
    {
        if (jsonFile != null)
        {
            levelData = JsonUtility.FromJson<CallingHornLevelData>(jsonFile.text);
        }
        else
        {
            Debug.LogError("JSON file is missing!");
        }
    }

    private string GetResourcePath(string fullPath)
    {
        return fullPath.Replace(".png", "").Replace(".mp3", "");
    }

    private void CheckConnectionAndMic()
    {
        if (Microphone.devices.Length == 0 || Application.internetReachability == NetworkReachability.NotReachable)
        {
            isOfflineMode = true;
            speakButtonText.text = "I'm Ready\n(Next)";
        }
        else
        {
            isOfflineMode = false;
            speakButtonText.text = "Hold to Speak";
        }
    }

    private void StartRound()
    {
        if (currentRound >= levelData.items.Count)
        {
            StartCoroutine(TokenObtainedSequence());
            return;
        }

        currentItem = levelData.items[currentRound];
        imagesContainer.gameObject.SetActive(false);
        statusText.text = "Listen to the Horn";

        currentHornAudio = Resources.Load<AudioClip>(GetResourcePath(currentItem.audio));

        PlayHornAudio();
    }

    public void PlayHornAudio()
    {
        if (currentHornAudio != null)
        {
            mainAudioSource.PlayOneShot(currentHornAudio);
            StartCoroutine(PlayWaveAnimations());
        }
    }

    private IEnumerator PlayWaveAnimations()
    {
        foreach (var wave in waveAnimations) { wave.SetActive(true); yield return new WaitForSeconds(0.2f); }
        yield return new WaitForSeconds(0.5f);
        foreach (var wave in waveAnimations) { wave.SetActive(false); }
    }

    private void SetupSpeakButtonEvents()
    {
        EventTrigger trigger = speakButton.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entryDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        entryDown.callback.AddListener((data) => { OnSpeakDown(); });
        trigger.triggers.Add(entryDown);

        EventTrigger.Entry entryUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        entryUp.callback.AddListener((data) => { OnSpeakUp(); });
        trigger.triggers.Add(entryUp);
    }

    private void OnSpeakDown()
    {
        if (isOfflineMode) return;

        statusText.text = "Listening...";
        recordedClip = Microphone.Start(null, false, 5, 16000);
        isRecording = true;
    }

    private void OnSpeakUp()
    {
        if (isOfflineMode)
        {
            TriggerStepTwo();
            return;
        }

        if (isRecording)
        {
            int position = Microphone.GetPosition(null);
            Microphone.End(null);
            isRecording = false;

            if (position > 0)
            {
                statusText.text = "Analyzing...";

                // Qeyd olunan səs klipini kəsirik ki, yersiz uzun sükut olmasın
                AudioClip trimmedClip = TrimSilenceFromAudioClip(recordedClip, position);
                if (trimmedClip != null) recordedClip = trimmedClip;

                var samples = new float[position * recordedClip.channels];
                recordedClip.GetData(samples, 0);
                audioBytes = EncodeAsWAV(samples, recordedClip.frequency, recordedClip.channels);

                SendToHuggingFace();
            }
        }
    }

    // Mikrofondan gələn səsin boşluqlarını təmizləmək üçün köməkçi
    private AudioClip TrimSilenceFromAudioClip(AudioClip clip, int position)
    {
        if (position == 0) return clip;
        float[] data = new float[position * clip.channels];
        clip.GetData(data, 0);
        AudioClip newClip = AudioClip.Create(clip.name, position, clip.channels, clip.frequency, false);
        newClip.SetData(data, 0);
        return newClip;
    }

    private void SendToHuggingFace()
    {
        HuggingFaceAPI.AutomaticSpeechRecognition(audioBytes, response => {
            string recognizedText = response.Trim().ToLower();
            string target = currentItem.sentence.ToLower();

            if (recognizedText.Contains(target) || target.Contains(recognizedText))
            {
                statusText.text = "Correct pronunciation!";

                // YENİ: GDD Sətir 276-ya əsasən oyunçunun öz səsini təkrar edirik
                if (recordedClip != null)
                {
                    mainAudioSource.PlayOneShot(recordedClip);
                    Invoke("TriggerStepTwo", recordedClip.length + 0.5f);
                }
                else
                {
                    Invoke("TriggerStepTwo", 1f);
                }
            }
            else
            {
                statusText.text = "Try again!";
                mainAudioSource.PlayOneShot(tryAgainSound);
            }
        }, error => {
            statusText.text = "Error, switching to offline mode.";
            isOfflineMode = true;
            speakButtonText.text = "Next";
        });
    }

    private void TriggerStepTwo()
    {
        statusText.text = "Choose the correct picture";
        speakButton.interactable = false;
        imagesContainer.gameObject.SetActive(true);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            string imgPath = GetResourcePath(currentItem.images[i].file);
            Sprite loadedSprite = Resources.Load<Sprite>(imgPath);

            optionImages[i].sprite = loadedSprite;

            if (currentItem.images[i].is_correct)
            {
                currentCorrectSprite = loadedSprite;
            }

            int index = i;
            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnImageSelected(optionImages[index].sprite));
        }
    }

    // YENİ: Lampy Kömək Sistemi (GDD Sətir 295)
    private void UseLampyHint()
    {
        // Əgər limit dolubsa və ya şəkillər hələ ekranda yoxdursa, işləmir
        if (hintsUsed >= maxHints || !imagesContainer.gameObject.activeSelf) return;

        hintsUsed++;
        if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");

        for (int i = 0; i < optionImages.Length; i++)
        {
            if (optionImages[i].sprite == currentCorrectSprite)
            {
                Image btnImage = optionButtons[i].GetComponent<Image>();
                if (btnImage != null)
                {
                    Color originalColor = btnImage.color;
                    btnImage.DOColor(Color.green, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => {
                        btnImage.color = originalColor;
                    });
                }
                break;
            }
        }
    }

    private void OnImageSelected(Sprite selectedSprite)
    {
        imagesContainer.gameObject.SetActive(false);

        if (selectedSprite == currentCorrectSprite)
        {
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");
            mainAudioSource.PlayOneShot(correctFanfare);
            statusText.text = "Great job!";

            currentRound++;
            Invoke("StartRound", 2f);
        }
        else
        {
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Sad");
            mainAudioSource.PlayOneShot(incorrectCorrection);
            statusText.text = "Oops! Look at the correct one.";

            StartCoroutine(ShowCorrectAnswerBriefly());
        }

        speakButton.interactable = true;
    }

    private IEnumerator ShowCorrectAnswerBriefly()
    {
        imagesContainer.gameObject.SetActive(true);
        foreach (var btn in optionButtons) { btn.gameObject.SetActive(false); }

        optionButtons[1].gameObject.SetActive(true);
        optionImages[1].sprite = currentCorrectSprite;
        optionImages[1].transform.DOScale(1.2f, 0.5f).SetLoops(2, LoopType.Yoyo);
        for (int i = 0; i < optionImages.Length; i++)
        {
            if (optionImages[i].sprite == currentCorrectSprite)
            {
                Image btnImage = optionButtons[i].GetComponent<Image>();
                if (btnImage != null)
                {
                    Color originalColor = btnImage.color;
                    btnImage.DOColor(Color.green, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => {
                        btnImage.color = originalColor;
                    });
                }
                break;
            }
        }

        yield return new WaitForSeconds(3f);

        foreach (var btn in optionButtons) { btn.gameObject.SetActive(true); }
        TriggerStepTwo();
    }

    // ==========================================
    // TOKEN VƏ YADDAŞ SİSTEMİ 
    // ==========================================
    private IEnumerator TokenObtainedSequence()
    {
        statusText.text = "Token of Knowledge Earned!";
        speakButton.gameObject.SetActive(false);

        if (blurOverlay != null)
        {
            blurOverlay.gameObject.SetActive(true);
            blurOverlay.DOFade(1, 0.8f);
        }

        yield return new WaitForSeconds(0.8f);

        if (mainAudioSource != null && tokenGotClip != null)
        {
            mainAudioSource.PlayOneShot(tokenGotClip);
        }

        if (tokenSign != null) tokenSign.SetActive(true);

        if (PlayerPrefs.GetInt("CallingHornCompleted_Lvl1", 0) == 0)
        {
            if (tokenIcon != null)
            {
                tokenIcon.gameObject.SetActive(true);
                tokenIcon.DOScale(1.2f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
        }
        else
        {
            if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        }
    }

    private void OnTokenCollected()
    {
        if (mainAudioSource != null && tokenTouchClip != null)
        {
            mainAudioSource.PlayOneShot(tokenTouchClip);
        }

        if (tokenIcon != null) tokenIcon.DOKill();

        if (PlayerPrefs.GetInt("CallingHornCompleted_Lvl1", 0) == 0)
        {
            gameData.tokens++;
            SaveSystem.Save(gameData);
            PlayerPrefs.SetInt("CallingHornCompleted_Lvl1", 1);
            PlayerPrefs.Save();
        }

        if (tokenSign != null) tokenSign.SetActive(false);

        StartCoroutine(ReturnToMapRoutine());
    }

    private IEnumerator ReturnToMapRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        if (blurOverlay != null)
        {
            blurOverlay.DOFade(0, 0.3f).OnComplete(() => SceneManager.LoadScene("WorkshopScene"));
        }
        else
        {
            SceneManager.LoadScene("WorkshopScene");
        }
    }

    private byte[] EncodeAsWAV(float[] samples, int frequency, int channels)
    {
        using (var memoryStream = new MemoryStream(44 + samples.Length * 2))
        {
            using (var writer = new BinaryWriter(memoryStream))
            {
                writer.Write("RIFF".ToCharArray()); writer.Write(36 + samples.Length * 2);
                writer.Write("WAVE".ToCharArray()); writer.Write("fmt ".ToCharArray());
                writer.Write(16); writer.Write((ushort)1); writer.Write((ushort)channels);
                writer.Write(frequency); writer.Write(frequency * channels * 2);
                writer.Write((ushort)(channels * 2)); writer.Write((ushort)16);
                writer.Write("data".ToCharArray()); writer.Write(samples.Length * 2);
                foreach (var sample in samples) { writer.Write((short)(sample * short.MaxValue)); }
            }
            return memoryStream.ToArray();
        }
    }
}