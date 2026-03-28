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
    public string introDialogueID = "OC_1"; // Raund 1-dən əvvəl
    public string midDialogueID = "OC_4";   // Raund 2-dən əvvəl
    public string outroDialogueID = "OC_6"; // Oyun bitəndə

    [Header("Əsas UI Elementləri")]
    // DƏYİŞİKLİK: 2 Ayrı Kart Xanası (İnspectorda bunları bağla)
    public Flashcard learnFlashcard; // Raund 1 üçün kart
    public Flashcard quizFlashcard;  // Raund 2 və 3 üçün kart
    private Flashcard currentFlashcard; // Kod özü arxa planda idarə edəcək

    public Button nextButton;
    public Button backButton;
    public Slider progressBar;
    public GameObject gameUI;
    public TextMeshProUGUI progressText;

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
    public Button flipButton;
    public Button imReadyButton;

    public Image roundImage;
    public Sprite[] roundSprites;

    // Daxili Dəyişənlər
    private List<VocabCard> allCards = new List<VocabCard>();
    private List<VocabCard> activeDeck = new List<VocabCard>();
    private VocabCard currentCardData;

    private GameRound currentRound = GameRound.Round1_Learn;
    public int round1Index = 0;
    private int totalCardsInRound;
    private int correctAnswers = 0;

    private void Awake() => Instance = this;

    private void Start()
    {
        gameUI.SetActive(true);
        quizPanel.SetActive(false);
        imReadyButton.gameObject.SetActive(false);
        flipButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        if (backButton != null) backButton.gameObject.SetActive(false);

        // Başlanğıcda hər iki kartı gizlədirik ki, dialoq vaxtı görünməsinlər
        if (learnFlashcard != null) learnFlashcard.gameObject.SetActive(false);
        if (quizFlashcard != null) quizFlashcard.gameObject.SetActive(false);

        nextButton.onClick.AddListener(OnNextButtonClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackButtonClicked);

        imReadyButton.onClick.AddListener(() =>
        {
            progressText.text = "";
        });

        LoadData();

        // 1-ci HİSSƏ: İNTRO BAŞLAYIR (OC_1 -> OC_2 -> OC_3)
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
    public void removeProgressBar()
    {
        progressText.text = "";
        backButton.gameObject.SetActive(false);
    }
    private void StartRound(GameRound round)
    {
        currentRound = round;
        correctAnswers = 0;

        // DƏYİŞİKLİK: Raund-a görə hansı kartın aktiv olacağını seçirik
        if (currentRound == GameRound.Round1_Learn)
        {
            currentFlashcard = learnFlashcard;
            if (quizFlashcard != null) quizFlashcard.gameObject.SetActive(false);
        }
        else
        {
            currentFlashcard = quizFlashcard;
            if (learnFlashcard != null) learnFlashcard.gameObject.SetActive(false);
        }

        // Seçilmiş kartı aktiv edirik
        currentFlashcard.gameObject.SetActive(true);

        roundImage.sprite = roundSprites[(int)round];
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
        if (currentRound != GameRound.Round1_Learn && activeDeck.Count == 0)
        {
            CheckRoundProgression();
            return;
        }

        if (currentRound == GameRound.Round1_Learn)
            currentCardData = allCards[round1Index];
        else
            currentCardData = activeDeck[0];

        Sprite cardImg = Resources.Load<Sprite>(currentCardData.imagePath);
        AudioClip cardAudio = Resources.Load<AudioClip>(currentCardData.audioPath);
        string targetTranslation = GetTranslation(currentCardData);

        currentFlashcard.SetupCard(currentCardData.en, targetTranslation, cardImg, cardAudio, currentRound);

        if (currentRound == GameRound.Round1_Learn)
        {
            quizPanel.SetActive(false);
            flipButton.gameObject.SetActive(true);
            imReadyButton.gameObject.SetActive(false);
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
            optionButtons[i].interactable = true;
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
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.Correct);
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
        ShowNextCard();
    }

    public void OnCardFlipped()
    {
        //if (currentRound == GameRound.Round1_Learn)
        //{
        //    if (round1Index == allCards.Count - 1)
        //    {
        //        CheckRoundProgression();
        //    }
        //}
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
            FinishGame();
        }
    }

    private void ShowReadyScreen(GameRound nextRound)
    {
        quizPanel.SetActive(false);

        imReadyButton.gameObject.SetActive(true);
        imReadyButton.onClick.RemoveAllListeners();
        imReadyButton.onClick.AddListener(() => {
            flipButton.gameObject.SetActive(false);
            imReadyButton.gameObject.SetActive(false);

            // DƏYİŞİKLİK: Dialoq gedən vaxt kartın ekranda qalmaması üçün onu gizlədirik
            if (currentFlashcard != null) currentFlashcard.gameObject.SetActive(false);

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.Click);

            if (nextRound == GameRound.Round2_Native)
            {
                DialogueManager.Instance.OnDialogueEnded += OnMidDialogueFinished;
                DialogueManager.Instance.StartDialogue(midDialogueID);
            }
            else
            {
                StartRound(nextRound);
            }
        });
    }

    private void OnMidDialogueFinished()
    {
        DialogueManager.Instance.OnDialogueEnded -= OnMidDialogueFinished;
        StartRound(GameRound.Round2_Native);
    }

    private void UpdateProgressBar()
    {
        if (progressBar != null && totalCardsInRound > 0)
        {
            progressText.text = $"{correctAnswers + 1}/{totalCardsInRound}";
        }
    }

    private void FinishGame()
    {
        if (currentFlashcard != null) currentFlashcard.gameObject.SetActive(false);

        PlayerPrefs.SetInt("Tokens", PlayerPrefs.GetInt("Tokens", 0) + 1);
        int currentLevelNumber = 1;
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