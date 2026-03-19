using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class OracleCardsManager : MonoBehaviour
{
    public static OracleCardsManager Instance;

    [Header("Verilənlər (Data)")]
    public TextAsset jsonFile;
    public string introDialogueID = "OC_1";
    public string outroDialogueID = "OC_2";

    [Header("Əsas UI Elementləri")]
    public Flashcard currentFlashcard; // Səhnədəki hazır duran kart
    public Button nextButton;          // Round 1-də Forward (İrəli)
    public Button backButton;          // Round 1-də Back (Geri)
    public Slider progressBar;
    public GameObject gameUI;

    [Header("Quiz UI (Round 2 & 3)")]
    public GameObject quizPanel;
    public Button[] optionButtons;
    public TextMeshProUGUI[] optionTexts;

    [Header("Lampy (Reaksiyalar)")]
    public Animator lampyAnimator;
    public Sprite lampyHappy;
    public Sprite lampySad;
    public Sprite lampyNeutral;

    [Header("Naviqasiya Düymələri")]
    public Button flipButton;     // Kartı çevirmək üçün
    public Button imReadyButton;  // Növbəti raunda keçmək üçün

    // Daxili Dəyişənlər
    private List<VocabCard> allCards = new List<VocabCard>();
    private List<VocabCard> activeDeck = new List<VocabCard>();
    private VocabCard currentCardData;

    private GameRound currentRound = GameRound.Round1_Learn;
    private int round1Index = 0;
    private int totalCardsInRound;
    private int correctAnswers = 0;

    private void Awake() => Instance = this;

    private void Start()
    {
        // Başlanğıcda hər şeyi gizlədirik
        gameUI.SetActive(false);
        quizPanel.SetActive(false);
        imReadyButton.gameObject.SetActive(false);
        flipButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        if (backButton != null) backButton.gameObject.SetActive(false);

        // Düymə Listener-ləri
        nextButton.onClick.AddListener(OnNextButtonClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackButtonClicked);

        // Flip düyməsini aktiv edirik
        flipButton.onClick.AddListener(() => {
            AudioManager.Instance.PlaySFX(SoundType.Click);
        });
        imReadyButton.onClick.AddListener(() => {
            AudioManager.Instance.PlaySFX(SoundType.Click);
        });
        // I'm Ready düyməsinin funksiyası CheckRoundProgression-da dinamik təyin olunacaq
        //if (lampyAnimator != null) lampyAnimator.sprite = lampyNeutral;

        LoadData();

        DialogueManager.Instance.OnDialogueEnded += OnIntroFinished;
        DialogueManager.Instance.StartDialogue(introDialogueID);
    }

    private void LoadData()
    {
        if (jsonFile != null)
        {
            LevelData data = JsonUtility.FromJson<LevelData>(jsonFile.text);
            allCards = data.cards;
        }
    }

    private void OnIntroFinished()
    {
        DialogueManager.Instance.OnDialogueEnded -= OnIntroFinished;
        gameUI.SetActive(true);
        StartRound(GameRound.Round1_Learn);
    }

    private void StartRound(GameRound round)
    {
        currentRound = round;
        correctAnswers = 0;
        currentFlashcard.gameObject.SetActive(true); // Kartı yenidən açırıq

        if (currentRound == GameRound.Round1_Learn)
        {
            round1Index = 0;
            totalCardsInRound = allCards.Count;
        }
        else
        {
            activeDeck = new List<VocabCard>(allCards);
            ShuffleDeck(activeDeck);
            totalCardsInRound = activeDeck.Count;
        }

        UpdateProgressBar();
        ShowNextCard();
    }

    private void ShowNextCard()
    {
        // Raund bitmə yoxlanışı
        if (currentRound != GameRound.Round1_Learn && activeDeck.Count == 0)
        {
            CheckRoundProgression();
            return;
        }

        if (currentRound == GameRound.Round1_Learn)
            currentCardData = allCards[round1Index];
        else
            currentCardData = activeDeck[0];

        // Məlumatları yeniləyirik
        Sprite cardImg = Resources.Load<Sprite>(currentCardData.imagePath);
        AudioClip cardAudio = Resources.Load<AudioClip>(currentCardData.audioPath);
        string targetTranslation = GetTranslation(currentCardData);

        currentFlashcard.SetupCard(currentCardData.en, targetTranslation, cardImg, cardAudio, currentRound);

        // UI-nı raunda uyğun tənzimləyirik
        if (currentRound == GameRound.Round1_Learn)
        {
            quizPanel.SetActive(false);
            flipButton.gameObject.SetActive(true);
            //nextButton.gameObject.SetActive(false);
            if (backButton != null) backButton.gameObject.SetActive(round1Index > 0);
        }
        else
        {
            flipButton.gameObject.SetActive(false);
            if (backButton != null) backButton.gameObject.SetActive(false);
            SetupQuizRound(targetTranslation);
        }
    }

    private void SetupQuizRound(string correctTranslation)
    {
        quizPanel.SetActive(true);
        nextButton.gameObject.SetActive(false);

        List<string> options = new List<string>();
        string correctAnswer = currentRound == GameRound.Round2_Native ? correctTranslation : currentCardData.en;
        options.Add(correctAnswer);

        while (options.Count < optionButtons.Length)
        {
            VocabCard randomCard = allCards[Random.Range(0, allCards.Count)];
            string wrongAnswer = currentRound == GameRound.Round2_Native ? GetTranslation(randomCard) : randomCard.en;
            if (!options.Contains(wrongAnswer)) options.Add(wrongAnswer);
        }

        ShuffleList(options);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            string answer = options[i];
            optionTexts[i].text = answer.ToUpper();
            optionButtons[i].interactable = true; // Düymələri yenidən aktiv edirik
            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnOptionSelected(answer, correctAnswer));
        }
    }

    private void OnOptionSelected(string selectedAnswer, string correctAnswer)
    {
        foreach (var btn in optionButtons) btn.interactable = false;

        if (selectedAnswer == correctAnswer)
        {
            correctAnswers++;
            activeDeck.RemoveAt(0);
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");
            AudioManager.Instance.PlaySFX(SoundType.Correct);

        }
        else
        {
            correctAnswers = Mathf.Max(0, correctAnswers - 1);
            VocabCard temp = activeDeck[0];
            activeDeck.RemoveAt(0);
            activeDeck.Add(temp);
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Sad");

        }

        currentFlashcard.FlipCard();
        UpdateProgressBar();
        StartCoroutine(WaitAndShowNextCard());
    }

    private IEnumerator WaitAndShowNextCard()
    {
        yield return new WaitForSeconds(1.5f);
        //if (lampyAnimator != null) lampyAnimator.sprite = lampyNeutral;
        ShowNextCard();
    }

    public void OnCardFlipped()
    {
        if (currentRound == GameRound.Round1_Learn)
        {
            nextButton.gameObject.SetActive(true); // Kart çevrildisə "İrəli" çıxır
            flipButton.gameObject.SetActive(false);
        }
    }

    private void OnNextButtonClicked()
    {
        if (currentRound == GameRound.Round1_Learn)
        {
            if (round1Index < allCards.Count - 1)
            {
                round1Index++;
                correctAnswers = Mathf.Max(correctAnswers, round1Index);
                UpdateProgressBar();
                ShowNextCard();
            }
            else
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
            ShowNextCard();
        }
    }

    private void CheckRoundProgression()
    {
        // Raundlar arası "I am ready" ekranını göstəririk
        if (currentRound == GameRound.Round1_Learn)
            ShowReadyScreen(GameRound.Round2_Native);
        else if (currentRound == GameRound.Round2_Native)
            ShowReadyScreen(GameRound.Round3_English);
        else
            FinishGame();
    }

    private void ShowReadyScreen(GameRound nextRound)
    {
        // UI-ı təmizləyirik
        currentFlashcard.gameObject.SetActive(false);
        quizPanel.SetActive(false);
        flipButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        if (backButton != null) backButton.gameObject.SetActive(false);

        // I'm Ready düyməsini qururuq
        imReadyButton.gameObject.SetActive(true);
        imReadyButton.onClick.RemoveAllListeners();
        imReadyButton.onClick.AddListener(() => {
            imReadyButton.gameObject.SetActive(false);
            StartRound(nextRound);
        });
        Debug.Log($"Oyunçu {nextRound} üçün hazır olmağını gözləyirik...");
    }

    private void UpdateProgressBar()
    {
        if (progressBar != null && totalCardsInRound > 0)
        {
            progressBar.value = (float)correctAnswers / totalCardsInRound;
        }
    }

    private void FinishGame()
    {
        gameUI.SetActive(false);
        currentFlashcard.gameObject.SetActive(false);

        // LEVEL KEÇMƏ VƏ TOKEN SİSTEMİ
        PlayerPrefs.SetInt("Tokens", PlayerPrefs.GetInt("Tokens", 0) + 1);

        // Əgər Level 1-dirsə, UnlockedLevel-i 2 edirik (World Map-da kilitləri açmaq üçün)
        int currentLevelNumber = 1; // Bu levelin nömrəsi
        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 1);
        if (currentLevelNumber >= unlocked)
        {
            PlayerPrefs.SetInt("UnlockedLevel", currentLevelNumber + 1);
        }
        PlayerPrefs.Save();

        DialogueManager.Instance.OnDialogueEnded += OnOutroFinished;
        DialogueManager.Instance.StartDialogue(outroDialogueID);
    }

    private void OnOutroFinished()
    {
        DialogueManager.Instance.OnDialogueEnded -= OnOutroFinished;
        GameManager.Instance.OpenScene((int)Scenes.MAP);
    }

    private string GetTranslation(VocabCard item)
    {
        Lang currentLang = DialogueManager.Instance.selectedLanguage;
        switch (currentLang)
        {
            case Lang.ES: return item.es;
            case Lang.PT: return item.pt;
            case Lang.CAT: return item.ca;
            default: return item.en;
        }
    }

    private void ShuffleDeck(List<VocabCard> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            VocabCard temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    private void ShuffleList(List<string> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            string temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}