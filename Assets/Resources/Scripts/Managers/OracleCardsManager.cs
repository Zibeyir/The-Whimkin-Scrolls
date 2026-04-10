using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System.IO;

public class OracleCardsManager : MonoBehaviour
{
    public static OracleCardsManager Instance;

    [Header("UI & Flashcards")]
    public Flashcard flashcard;
    public GameObject gameUI;
    public GameObject quizPanel;
    public CanvasGroup blurOverlay;

    [Header("Token Sequence UI")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;

    [Header("Audio - Mika")]
    public AudioSource mikaFeedbackSource;
    public AudioSource englishWordSource;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;

    [Header("Audio & Anim - Lampy")]
    public Animator lampyAnimator;         // Lampy-nin animatoru (Happy/Sad/Spin üçün)
    public AudioSource lampyAudioSource;   // Lampy-nin səsləri üçün
    public AudioClip[] lampyHappyClips;    // Lampy sevinəndə
    public AudioClip[] lampySadClips;      // Lampy pis olanda

    // YENİ ƏLAVƏ OLUNAN HİSSƏ: Lampy Hint (Kömək) üçün
    public Button lampyButton;             // Lampy-nin üstünə basmaq üçün UI düyməsi
    private int hintsUsed = 0;             // Neçə dəfə kömək alınıb
    private int maxHints = 2;              // Maksimum kömək sayı

    [Header("Controls")]
    public Button nextButton;
    public Button backButton;
    public Button imReadyButton;
    public Button flipButton;
    public Slider progressBar;
    public TextMeshProUGUI progressText;
    public Image roundImage;
    public Sprite[] roundSprites;
    public Button[] optionButtons;
    public TextMeshProUGUI[] optionTexts;

    [Header("Data")]
    public TextAsset jsonFile;
    public string introDialogueID = "OC_1";

    private List<VocabCard> allCards = new List<VocabCard>();
    private List<VocabCard> activeDeck = new List<VocabCard>();
    private PlayerData gameData;
    private GameRound currentRound;
    private VocabCard currentCardData;

    private int round1Index = 0;
    private int totalCardsInRound = 0;
    private int correctAnswers = 0;

    void Awake()
    {
        Instance = this;
        gameData = SaveSystem.Load();
    }

    void Start()
    {
        gameUI.SetActive(true);
        quizPanel.SetActive(false);
        imReadyButton.gameObject.SetActive(false);
        flipButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        tokenSign.SetActive(false);

        if (blurOverlay != null)
        {
            blurOverlay.alpha = 0;
            blurOverlay.gameObject.SetActive(false);
        }

        if (flashcard != null) flashcard.gameObject.SetActive(false);

        nextButton.onClick.AddListener(OnNextButtonClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackButtonClicked);
        tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // YENİ: Lampy düyməsinə klikləyəndə kömək funksiyasını işə salırıq
        if (lampyButton != null) lampyButton.onClick.AddListener(UseLampyHint);

        LoadData();

        if (DialogueManager.Instance != null && !string.IsNullOrEmpty(introDialogueID))
        {
            DialogueManager.Instance.OnDialogueEnded += OnIntroFinished;
            DialogueManager.Instance.StartDialogue(introDialogueID, DialogueKey.OracleStart);
        }
        else
        {
            StartRound(GameRound.Round1_Learn);
        }
    }

    private void OnIntroFinished()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.OnDialogueEnded -= OnIntroFinished;

        StartRound(GameRound.Round1_Learn);
    }

    private void StartRound(GameRound round)
    {
        currentRound = round;
        bool isLearn = (currentRound == GameRound.Round1_Learn);

        flashcard.gameObject.SetActive(true);

        // YENİ: Yeni raund başlayanda kömək (hint) sayğacını sıfırlayırıq
        hintsUsed = 0;

        if (roundImage != null && roundSprites.Length > (int)round)
        {
            roundImage.sprite = roundSprites[(int)round];
        }

        if (isLearn)
        {
            round1Index = 0;
            totalCardsInRound = allCards.Count;
            correctAnswers = 1;
        }
        else
        {
            activeDeck = new List<VocabCard>(allCards);
            ShuffleList(activeDeck);
            totalCardsInRound = activeDeck.Count;
            correctAnswers = 0;
        }

        UpdateProgressBar();
        ShowNextCard();
    }

    private void ShowNextCard()
    {
        if (currentRound != GameRound.Round1_Learn && activeDeck.Count == 0)
        {
            CheckRoundProgression();
            return;
        }

        currentCardData = (currentRound == GameRound.Round1_Learn) ? allCards[round1Index] : activeDeck[0];

        string targetTrans = GetTranslation(currentCardData);
        Sprite img = Resources.Load<Sprite>(currentCardData.imagePath);
        AudioClip audio = Resources.Load<AudioClip>(currentCardData.audioPath);

        flashcard.SetupCard(currentCardData.en, targetTrans, img, audio, currentRound);

        if (currentRound != GameRound.Round1_Learn && audio != null && englishWordSource != null)
        {
            englishWordSource.PlayOneShot(audio);
        }

        if (currentRound == GameRound.Round1_Learn)
        {
            quizPanel.SetActive(false);
            flipButton.gameObject.SetActive(true);

            if (backButton != null) backButton.gameObject.SetActive(round1Index > 0);
            if (nextButton != null) nextButton.gameObject.SetActive(true);
        }
        else
        {
            flipButton.gameObject.SetActive(false);
            if (backButton != null) backButton.gameObject.SetActive(false);
            SetupQuizRound(targetTrans);
        }
    }

    private void SetupQuizRound(string correctTranslation)
    {
        quizPanel.SetActive(true);
        if (nextButton != null) nextButton.gameObject.SetActive(false);

        string correctAnswer = (currentRound == GameRound.Round2_Native) ? correctTranslation : currentCardData.en;
        List<string> options = new List<string> { correctAnswer };

        while (options.Count < optionButtons.Length)
        {
            VocabCard randomCard = allCards[Random.Range(0, allCards.Count)];
            string wrongAnswer = (currentRound == GameRound.Round2_Native) ? GetTranslation(randomCard) : randomCard.en;

            if (!options.Contains(wrongAnswer))
            {
                options.Add(wrongAnswer);
            }
        }

        ShuffleList(options);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            string ans = options[i];
            optionTexts[i].text = ans.ToUpper();
            optionButtons[i].interactable = true;

            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnOptionSelected(ans, correctAnswer));
        }
    }

    private void OnOptionSelected(string selectedAnswer, string correctAnswer)
    {
        foreach (var btn in optionButtons) btn.interactable = false;

        bool isCorrect = (selectedAnswer == correctAnswer);

        if (isCorrect)
        {
            if (mikaFeedbackSource != null && mikaCorrectClips.Length > 0)
                mikaFeedbackSource.PlayOneShot(mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)]);

            if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");
            if (lampyAudioSource != null && lampyHappyClips.Length > 0)
                lampyAudioSource.PlayOneShot(lampyHappyClips[Random.Range(0, lampyHappyClips.Length)]);

            activeDeck.RemoveAt(0);
        }
        else
        {
            if (mikaFeedbackSource != null && mikaIncorrectClips.Length > 0)
                mikaFeedbackSource.PlayOneShot(mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);

            if (lampyAnimator != null) lampyAnimator.SetTrigger("Sad");
            if (lampyAudioSource != null && lampySadClips.Length > 0)
                lampyAudioSource.PlayOneShot(lampySadClips[Random.Range(0, lampySadClips.Length)]);

            VocabCard temp = activeDeck[0];
            activeDeck.RemoveAt(0);
            activeDeck.Add(temp);
        }

        correctAnswers = totalCardsInRound - activeDeck.Count;

        flashcard.FlipCard();
        UpdateProgressBar();

        StartCoroutine(WaitAndShowNextCard());
    }

    // YENİ: LAMPY HINT FUNKSİYASI
    private void UseLampyHint()
    {
        // Əgər limit dolubsa, öyrənmə raundundayıqsa və ya düymələr ekranda yoxdursa işləməsin
        if (hintsUsed >= maxHints || currentRound == GameRound.Round1_Learn || !quizPanel.activeSelf) return;

        hintsUsed++;

        // Lampy animasiyası (varsa)
        if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");

        // Düzgün cavabı tapırıq
        string correctAnswer = (currentRound == GameRound.Round2_Native) ? GetTranslation(currentCardData) : currentCardData.en;
        string correctUpper = correctAnswer.ToUpper();

        // Düymələri yoxlayırıq və düzgün olanı yaşıl rəngdə yandırıb söndürürük
        for (int i = 0; i < optionTexts.Length; i++)
        {
            if (optionTexts[i].text == correctUpper)
            {
                Image btnImage = optionButtons[i].GetComponent<Image>();
                if (btnImage != null)
                {
                    Color originalColor = btnImage.color;
                    // Düymə 2 dəfə yaşıl (Color.green) yanıb sönür
                    btnImage.DOColor(Color.green, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => {
                        btnImage.color = originalColor;
                    });
                }
                break;
            }
        }
    }

    private IEnumerator WaitAndShowNextCard()
    {
        yield return new WaitForSeconds(2.2f);
        ShowNextCard();
    }

    private void CheckRoundProgression()
    {
        if (currentRound == GameRound.Round1_Learn)
        {
            ShowReadyScreen(GameRound.Round2_Native);
        }
        else if (currentRound == GameRound.Round2_Native)
        {
            StartRound(GameRound.Round3_English);
        }
        else
        {
            StartCoroutine(TokenObtainedSequence());
        }
    }

    private void ShowReadyScreen(GameRound nextRound)
    {
        quizPanel.SetActive(false);
        imReadyButton.gameObject.SetActive(true);
        imReadyButton.onClick.RemoveAllListeners();

        imReadyButton.onClick.AddListener(() => {
            imReadyButton.gameObject.SetActive(false);
            if (flashcard != null) flashcard.gameObject.SetActive(false);

            if (nextRound == GameRound.Round2_Native)
            {
                StartRound(GameRound.Round2_Native);
            }
        });
    }

    private IEnumerator TokenObtainedSequence()
    {
        if (flashcard != null) flashcard.gameObject.SetActive(false);

        if (blurOverlay != null)
        {
            blurOverlay.gameObject.SetActive(true);
            blurOverlay.DOFade(1, 0.8f);
        }

        yield return new WaitForSeconds(0.8f);

        if (mikaFeedbackSource != null && tokenGotClip != null)
        {
            mikaFeedbackSource.PlayOneShot(tokenGotClip);
        }
        if (tokenSign != null) tokenSign.SetActive(true);

        if (PlayerPrefs.GetInt("OracleCompleted", 0) == 0)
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
        if (mikaFeedbackSource != null && tokenTouchClip != null)
        {
            mikaFeedbackSource.PlayOneShot(tokenTouchClip);
        }

        if (tokenIcon != null) tokenIcon.DOKill();

        if (PlayerPrefs.GetInt("OracleCompleted", 0) == 0)
        {
            gameData.tokens++;
            SaveSystem.Save(gameData);
            PlayerPrefs.SetInt("OracleCompleted", 1);
            PlayerPrefs.Save();
        }

        if (tokenSign != null) tokenSign.SetActive(false);

        StartCoroutine(ReturntoMapI());
    }

    IEnumerator ReturntoMapI()
    {
        yield return new WaitForSeconds(0.5f);
        ReturnToMap();
    }

    private void ReturnToMap()
    {
        if (blurOverlay != null)
        {
            blurOverlay.DOFade(0, 0.3f).OnComplete(() => SceneManager.LoadScene("MAP"));
        }
        else
        {
            GameManager.Instance.OpenScene((int)Scenes.MAP);
        }
    }

    private void UpdateProgressBar()
    {
        if (progressBar != null && totalCardsInRound > 0)
        {
            progressBar.value = (float)correctAnswers / totalCardsInRound;
            if (progressText != null) progressText.text = $"{correctAnswers}/{totalCardsInRound}";
        }
    }

    private void LoadData()
    {
        if (jsonFile != null)
        {
            LevelData data = JsonUtility.FromJson<LevelData>(jsonFile.text);
            allCards = data.cards;
        }
    }

    private void OnNextButtonClicked()
    {
        if (currentRound == GameRound.Round1_Learn)
        {
            if (round1Index < allCards.Count - 1)
            {
                round1Index++;
                correctAnswers = round1Index + 1;
                UpdateProgressBar();
                ShowNextCard();
            }
            else if (round1Index == allCards.Count - 1)
            {
                CheckRoundProgression();
            }
        }
    }

    private void OnBackButtonClicked()
    {
        if (currentRound == GameRound.Round1_Learn && round1Index > 0)
        {
            round1Index--;
            correctAnswers = round1Index + 1;
            UpdateProgressBar();
            ShowNextCard();
        }
    }

    private string GetTranslation(VocabCard item)
    {
        Lang currentLang = (Lang)gameData.selectedLanguage;

        switch (currentLang)
        {
            case Lang.ES: return item.es;
            case Lang.PT: return item.pt;
            case Lang.CAT: return item.ca;
            default: return item.en;
        }
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            T temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}