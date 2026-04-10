using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BoilingCauldronManager : MonoBehaviour
{
    public static BoilingCauldronManager Instance;

    [Header("UI Elements")]
    public GameObject gameUI;
    public TextMeshProUGUI scrollText;
    public Image cauldronImage;
    public Image waterImage;

    public RectTransform cauldronRect;
    public CanvasGroup blurOverlay;

    [Header("Ingredients Setup")]
    public Transform jarsContainer;
    public GameObject jarPrefab;
    public Transform cauldronDropZone;

    [Header("Token Sequence")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;

    [Header("Audio")]
    public AudioSource fxSource;
    public AudioSource mikaFeedbackSource;
    public AudioClip pouringLiquidClip;
    public AudioClip correctJingle;
    //public AudioClip boilingOverflowClip;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;

    [Header("Lampy & Hints")]
    public Animator lampyAnimator;
    public Button lampyButton;
    private int hintsUsed = 0;
    private int maxHints = 2;

    [Header("Tutorial & Debug")]
    public bool skipTutorial = false;
    public string introDialogueID = "BC_1";

    [Header("Level Data")]
    public TextAsset jsonFile;
    private List<string[]> currentLevelSentences = new List<string[]>();
    private Dictionary<string, Color> wordColorDictionary = new Dictionary<string, Color>();

    [System.Serializable]
    public class GrammarRule { public string type; public string hexColor; public string[] words; }
    [System.Serializable]
    public class CauldronLevelData { public int levelID; public string theme; public string[] sentences; }
    [System.Serializable]
    public class CauldronGameDataFile { public GrammarRule[] grammarRules; public CauldronLevelData[] levels; }

    private PlayerData gameData;
    private int currentSentenceIndex = 0;
    private int currentWordIndex = 0;
    private List<IngredientJar> activeJars = new List<IngredientJar>();
    private Color originalCauldronColor;

    // YENİ: Qazanın öz daxili level yaddaşı
    private int currentCauldronLevel = 1;

    void Awake()
    {
        Instance = this;
        gameData = SaveSystem.Load();
        if (cauldronImage != null) originalCauldronColor = cauldronImage.color;
    }

    void Start()
    {
        scrollText.text = "";
        if (tokenSign != null) tokenSign.SetActive(false);
        if (blurOverlay != null) { blurOverlay.alpha = 0; blurOverlay.gameObject.SetActive(false); }

        if (tokenCollectButton != null) tokenCollectButton.onClick.AddListener(OnTokenCollected);
        if (lampyButton != null) lampyButton.onClick.AddListener(UseLampyHint);

        // YENİ: Yaddaşdan qazanın neçənci leveldə olduğunu tapırıq (heç oynamayıbsa 1-ci level)
        currentCauldronLevel = PlayerPrefs.GetInt("CauldronCurrentLevel", 1);
        LoadLevelData(currentCauldronLevel);

        if (skipTutorial || gameData.hasSeenCauldronIntro)
        {
            StartGame();
        }
        else if (DialogueManager.Instance != null && !string.IsNullOrEmpty(introDialogueID))
        {
            DialogueManager.Instance.OnDialogueEnded += OnIntroFinished;
            DialogueManager.Instance.StartDialogue(introDialogueID, DialogueKey.BoilingStart);
        }
        else
        {
            StartGame();
        }
    }

    private void LoadLevelData(int levelToLoad)
    {
        if (jsonFile == null) return;
        CauldronGameDataFile data = JsonUtility.FromJson<CauldronGameDataFile>(jsonFile.text);

        if (data.grammarRules != null)
        {
            foreach (var rule in data.grammarRules)
            {
                Color ruleColor;
                if (ColorUtility.TryParseHtmlString(rule.hexColor, out ruleColor))
                {
                    foreach (string word in rule.words)
                        wordColorDictionary[word.ToLower()] = ruleColor;
                }
            }
        }

        bool levelFound = false;
        foreach (var level in data.levels)
        {
            if (level.levelID == levelToLoad)
            {
                foreach (string sentence in level.sentences)
                    currentLevelSentences.Add(sentence.Split(' '));
                levelFound = true;
                break;
            }
        }

        // YENİ: Əgər bütün 5 leveli bitiribsə (və ya səhv leveldirsə), ən sonuncu çətin leveli (Level 5) yükləsin
        if (!levelFound && data.levels.Length > 0)
        {
            var lastLevel = data.levels[data.levels.Length - 1];
            foreach (string sentence in lastLevel.sentences)
                currentLevelSentences.Add(sentence.Split(' '));
        }
    }

    private void OnIntroFinished()
    {
        if (DialogueManager.Instance != null) DialogueManager.Instance.OnDialogueEnded -= OnIntroFinished;

        PlayerPrefs.SetInt("HasSeenCauldronIntro", 1);
        StartGame();
    }

    private void StartGame()
    {
        currentSentenceIndex = 0;
        hintsUsed = 0;
        SetupSentence();
    }

    private Color GetColorForWord(string word)
    {
        string cleanWord = word.ToLower().Replace(".", "").Replace("?", "").Replace("’", "").Replace("'", "");
        if (wordColorDictionary.ContainsKey(cleanWord)) return wordColorDictionary[cleanWord];
        return Color.white;
    }

    private void SetupSentence()
    {
        scrollText.text = "";
        currentWordIndex = 0;

        foreach (var jar in activeJars) Destroy(jar.gameObject);
        activeJars.Clear();

        if (currentSentenceIndex >= currentLevelSentences.Count)
        {
            StartCoroutine(TokenObtainedSequence());
            return;
        }

        string[] words = currentLevelSentences[currentSentenceIndex];
        List<string> shuffledWords = new List<string>(words);
        ShuffleList(shuffledWords);

        foreach (string word in shuffledWords)
        {
            GameObject jarObj = Instantiate(jarPrefab, jarsContainer);
            IngredientJar jarScript = jarObj.GetComponent<IngredientJar>();
            jarScript.Setup(word, GetColorForWord(word));
            activeJars.Add(jarScript);
        }
    }

    public void TryAddWord(IngredientJar jar)
    {
        string[] currentSentence = currentLevelSentences[currentSentenceIndex];
        string expectedWord = currentSentence[currentWordIndex];

        if (jar.wordText.text == expectedWord)
        {
            if (fxSource != null) fxSource.PlayOneShot(pouringLiquidClip);
            if (fxSource != null) fxSource.PlayOneShot(correctJingle);
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");

            scrollText.text += (currentWordIndex == 0 ? "" : " ") + expectedWord;

            jar.AbsorbIntoCauldron(cauldronDropZone.position);
            activeJars.Remove(jar);
            currentWordIndex++;
            if (currentWordIndex >= currentSentence.Length)
                StartCoroutine(SentenceCompleteSequence());
        }
        else
        {
            //if (fxSource != null) fxSource.PlayOneShot(boilingOverflowClip);
            if (mikaFeedbackSource != null && mikaIncorrectClips != null && mikaIncorrectClips.Length > 0)
                mikaFeedbackSource.PlayOneShot(mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);
            if (lampyAnimator != null) lampyAnimator.SetTrigger("Sad");

            cauldronImage.DOColor(Color.red, 0.5f).SetLoops(2, LoopType.Yoyo).OnComplete(() => cauldronImage.color = originalCauldronColor);
            cauldronRect.DOShakeAnchorPos(0.9f, 15f);

            if (CauldronUIEffects.Instance != null) CauldronUIEffects.Instance.TriggerWrongBubbles();
            foreach (var activeJar in activeJars) activeJar.ResetPosition();
        }
    }
    public void GetWaterColor(Color myColor)
    {
        if (waterImage != null) waterImage.color = myColor;
    }
    private IEnumerator SentenceCompleteSequence()
    {
        if (mikaFeedbackSource != null && mikaCorrectClips.Length > 0)
            mikaFeedbackSource.PlayOneShot(mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)]);

        scrollText.transform.DOScale(1.2f, 0.3f).SetLoops(2, LoopType.Yoyo);
       

        yield return new WaitForSeconds(2.0f);

        currentSentenceIndex++;
        SetupSentence();
    }

    private void UseLampyHint()
    {
        if (hintsUsed >= maxHints || activeJars.Count == 0) return;
        hintsUsed++;
        if (lampyAnimator != null) lampyAnimator.SetTrigger("Happy");

        string expectedWord = currentLevelSentences[currentSentenceIndex][currentWordIndex];
        foreach (var jar in activeJars)
        {
            if (jar.wordText.text == expectedWord) { jar.FlashHint(); break; }
        }
    }

    private IEnumerator TokenObtainedSequence()
    {
        if (blurOverlay != null) { blurOverlay.gameObject.SetActive(true); blurOverlay.DOFade(1, 0.8f); }
        yield return new WaitForSeconds(0.8f);

        if (mikaFeedbackSource != null) mikaFeedbackSource.PlayOneShot(tokenGotClip);
        if (tokenSign != null) tokenSign.SetActive(true);

        if (PlayerPrefs.GetInt("CauldronCompleted_Lvl" + currentCauldronLevel, 0) == 0)
        {
            if (tokenIcon != null) { tokenIcon.gameObject.SetActive(true); tokenIcon.DOScale(1.2f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine); }
        }
        else { if (tokenIcon != null) tokenIcon.gameObject.SetActive(false); }
    }

    private void OnTokenCollected()
    {
        if (mikaFeedbackSource != null) mikaFeedbackSource.PlayOneShot(tokenTouchClip);
        if (tokenIcon != null) tokenIcon.DOKill();

        // YENİ: Token toplananda Leveli artırırıq
        if (PlayerPrefs.GetInt("CauldronCompleted_Lvl" + currentCauldronLevel, 0) == 0)
        {
            gameData.tokens++; SaveSystem.Save(gameData);
            PlayerPrefs.SetInt("CauldronCompleted_Lvl" + currentCauldronLevel, 1);

            // Növbəti dəfə girəndə bir sonrakı leveli açması üçün:
            //PlayerPrefs.SetInt("CauldronCurrentLevel", currentCauldronLevel + 1);

            PlayerPrefs.Save();
        }

        if (tokenSign != null) tokenSign.SetActive(false);
        StartCoroutine(ReturnToMapI());
    }

    IEnumerator ReturnToMapI()
    {
        yield return new WaitForSeconds(0.5f);
        if (blurOverlay != null) blurOverlay.DOFade(0, 0.3f).OnComplete(() => GameManager.Instance.OpenScene((int)Scenes.MAP));
        else GameManager.Instance.OpenScene((int)Scenes.MAP);
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++) { T temp = list[i]; int randomIndex = Random.Range(i, list.Count); list[i] = list[randomIndex]; list[randomIndex] = temp; }
    }
}