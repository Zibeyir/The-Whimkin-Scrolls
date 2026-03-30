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
    // DÜZƏLİŞ: Artıq yalnız bir kart var, hər üç raundda bu istifadə olunacaq
    public Flashcard flashcard;
    public GameObject gameUI;
    public GameObject quizPanel;
    public CanvasGroup blurOverlay;

    [Header("Token Sequence UI")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;

    [Header("Audio")]
    public AudioSource mikaFeedbackSource;
    public AudioSource englishWordSource;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;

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
    // CASSANDRA: "Show all dialogues at the beginning". 
    // Yalnız Intro istifadə olunacaq, Raund aralarında dialoq olmayacaq.
    public string introDialogueID = "OC_1";

    // Daxili Dəyişənlər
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
        // UI Başlanğıc vəziyyəti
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

        // Düymə dinləyiciləri
        nextButton.onClick.AddListener(OnNextButtonClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackButtonClicked);
        tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // Məlumatı yüklə
        LoadData();

        // CASSANDRA: Bütün dialoqları yalnız oyuna girəndə 1 dəfə göstəririk
        if (DialogueManager.Instance != null && !string.IsNullOrEmpty(introDialogueID))
        {
            DialogueManager.Instance.OnDialogueEnded += OnIntroFinished;
            DialogueManager.Instance.StartDialogue(introDialogueID);
        }
        else
        {
            // Əgər dialoq yoxdursa, birbaşa başla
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
        correctAnswers = 1;

        bool isLearn = (currentRound == GameRound.Round1_Learn);

        // DÜZƏLİŞ: Artıq sadəcə 1 kart var, onu aktivləşdiririk
        flashcard.gameObject.SetActive(true);

        if (roundImage != null && roundSprites.Length > (int)round)
        {
            roundImage.sprite = roundSprites[(int)round];
        }

        if (isLearn)
        {
            round1Index = 0;
            totalCardsInRound = allCards.Count;
        }
        else
        {
            activeDeck = new List<VocabCard>(allCards);
            ShuffleList(activeDeck);
            totalCardsInRound = activeDeck.Count;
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

        // DÜZƏLİŞ: Tək kartı konfiqurasiya edirik
        flashcard.SetupCard(currentCardData.en, targetTrans, img, audio, currentRound);

        // Cassandra: Round 2 və 3-də ingilis dili görünəndə audio çalınmalıdır
        if (currentRound != GameRound.Round1_Learn && audio != null && englishWordSource != null)
        {
            englishWordSource.PlayOneShot(audio);
        }

        if (currentRound == GameRound.Round1_Learn)
        {
            quizPanel.SetActive(false);
            flipButton.gameObject.SetActive(true);

            if (backButton != null) backButton.gameObject.SetActive(round1Index > 0);
            if (nextButton != null) nextButton.gameObject.SetActive(round1Index < allCards.Count - 1);

            if (round1Index == allCards.Count - 1)
            {
                CheckRoundProgression();
            }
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

        // Cassandra: Mika Feedback
        if (mikaFeedbackSource != null)
        {
            mikaFeedbackSource.PlayOneShot(isCorrect ? mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)] : mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);
        }

        if (isCorrect)
        {
            correctAnswers++;
            activeDeck.RemoveAt(0);
        }
        else
        {
            correctAnswers = Mathf.Max(0, correctAnswers - 1);
            VocabCard temp = activeDeck[0];
            activeDeck.RemoveAt(0);
            activeDeck.Add(temp);
        }

        // DÜZƏLİŞ: Tək kartı çeviririk
        flashcard.FlipCard();
        UpdateProgressBar();

        StartCoroutine(WaitAndShowNextCard());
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
            // DÜZƏLİŞ: Arada dialoq yoxdur, birbaşa Round 3-ə keçir!
            StartRound(GameRound.Round3_English);
        }
        else
        {
            // Bütün raundlar bitdi -> Token Animasiyası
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
                // DÜZƏLİŞ: Dialoqsuz birbaşa Round 2-ni başladır!
                StartRound(GameRound.Round2_Native);
            }
        });
    }

    // --- CASSANDRA'S POLISH PASS: TOKEN SEQUENCE ---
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

        if (tokenIcon != null)
        {
            tokenIcon.DOScale(1.2f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
    }

    private void OnTokenCollected()
    {
        if (mikaFeedbackSource != null && tokenTouchClip != null)
        {
            mikaFeedbackSource.PlayOneShot(tokenTouchClip);
        }

        if (tokenIcon != null) tokenIcon.DOKill();

        gameData.tokens++;
        SaveSystem.Save(gameData);

        if (tokenSign != null) tokenSign.SetActive(false);

        // DÜZƏLİŞ: Oyun bitəndə outro dialoqu yoxdur, birbaşa Map-ə qayıdır!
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

    // --- KÖMƏKÇİ METODLAR ---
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
        if (currentRound == GameRound.Round1_Learn && round1Index < allCards.Count - 1)
        {
            round1Index++;
            correctAnswers = Mathf.Max(correctAnswers, round1Index);
            UpdateProgressBar();
            ShowNextCard();
        }
    }

    private void OnBackButtonClicked()
    {
        if (currentRound == GameRound.Round1_Learn && round1Index > 0)
        {
            round1Index--;
            ShowNextCard();
        }
    }

    private string GetTranslation(VocabCard item)
    {
        // DÜZƏLİŞ: SaveSystem test üçün sönülü olduğundan, dili birbaşa PlayerPrefs-dən oxuyuruq
        int langIndex = PlayerPrefs.GetInt("SelectedLanguage", (int)Lang.ES);
        Lang currentLang = (Lang)langIndex;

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