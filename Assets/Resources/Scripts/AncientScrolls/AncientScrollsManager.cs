using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  AncientScrollsManager.cs
//  "The Ancient Scrolls" minigame-nin əsas idarəçisi.
//
//  Level məntiqi:
//    • PlayerData.ancientScrollsLevel → hansı JSON-u yüklə
//    • Hər level = ayrı JSON faylı: AncientScrolls_Level1.json, Level2.json...
//    • Level bitəndə ancientScrollsLevel++ edilib saxlanır
//    • Token yalnız bir dəfə — ancientScrollsLevelsDone[levelIndex]
//
//  Story axımı:
//    1. Möhürlü fırlanma açılış animasiyası
//    2. Hər sətir: şəkil + mətn + VO (Next/Back/Horn)
//    3. Sual: Question şəkli + 2 seçim
//    4. Düzgün → növbəti story (varsa), sonuncu → Token Sequence
// ─────────────────────────────────────────────────────────────

public class AncientScrollsManager : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════
    //  Inspector Bağlantıları
    // ═══════════════════════════════════════════════════════════

    [Header("━━ Data ━━")]
    [Tooltip("AncientScrolls_Level{N}.json faylları Resources/The Ancient Scrolls/ altında olmalıdır.")]
    //public string jsonFolderPath = "The Ancient Scrolls/Data";
    public TextAsset ancientScrollsJson;

    [Header("━━ Açılış Animasiyası ━━")]
    public Animator startAnimator;
    public GameObject GamePanel;
    public Image sealImage;
    public RectTransform scrollRect;
    public CanvasGroup scrollCanvas;
    public float scrollOpenDuration = 1.2f;

    [Header("━━ Story Paneli ━━")]
    public GameObject storyPanel;
    public Image storyImage;
    public TextMeshProUGUI storyText;
    public Button nextButton;
    public Button backButton;
    public Button hornButton;

    [Header("━━ Sual Paneli ━━")]
    public GameObject questionPanel;
    public Image questionImage;          // Question 1.png şəkli
    public TextMeshProUGUI questionText;
    public Button option1Button;
    public Button option2Button;
    public TextMeshProUGUI option1Text;
    public TextMeshProUGUI option2Text;

    [Header("━━ Magical Reveal ━━")]
    public ParticleSystem sparkleEffect; // Inspector-da bura parıltı (particle) sistemini atacaqsan
    public ParticleSystem StartsparkleEffect; // Inspector-da bura parıltı (particle) sistemini atacaqsan

    public float revealDuration = 1.5f;  // Sehrli fade-in nə qədər çəksin (saniyə)

    [Header("━━ Audio ━━")]
    public AudioSource voAudioSource;
    public AudioSource sfxAudioSource;
    public AudioSource mikaFeedbackSource;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;
    public AudioClip correctSFX;
    //public AudioClip wrongSFX;

    //[Header("━━ Lampy ━━")]
    //public Animator lampyAnimator;
    //public AudioSource lampyAudioSource;
    //public AudioClip[] lampyHappyClips;
    //public AudioClip[] lampySadClips;

    [Header("━━ Token Sequence UI ━━")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;
    public CanvasGroup blurOverlay;

    // ═══════════════════════════════════════════════════════════
    //  Private
    // ═══════════════════════════════════════════════════════════

    private AncientScrollsDatabase _db;
    private PlayerData _gameData;
    private int _currentLevel;   // PlayerData-dan oxunan level

    private int _storyIndex = 0;
    private int _lineIndex = 0;

    private AncientScrollsStory CurrentStory => _db.stories[_storyIndex];
    private AncientScrollsLine CurrentLine => CurrentStory.lines[_lineIndex];

    private static readonly int AnimHappy = Animator.StringToHash("Happy");
    private static readonly int AnimSad = Animator.StringToHash("Sad");

    // ═══════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ═══════════════════════════════════════════════════════════

    private void Start()
    {
        _gameData = SaveSystem.Load();
        _currentLevel = _gameData.ancientScrollsLevel;  // PlayerData-dan oxu

        // UI başlanğıc
        storyPanel.SetActive(false);
        questionPanel.SetActive(false);
        if (tokenSign != null) tokenSign.SetActive(false);
        if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        if (blurOverlay != null) { blurOverlay.alpha = 0; blurOverlay.gameObject.SetActive(false); }
        if (scrollCanvas != null) scrollCanvas.alpha = 0;

        // Düymələr
        nextButton.onClick.AddListener(OnNextClicked);
        backButton.onClick.AddListener(OnBackClicked);
        hornButton.onClick.AddListener(ReplayVO);
        if (tokenCollectButton != null)
            tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // Dialog + animasiya
        DialogueManager.Instance.OnDialogueEnded = OnIntroComplete;
        DialogueManager.Instance.StartDialogue("AS_1", DialogueKey.ScrollStart);
    }

    private void OnIntroComplete()
    {
        LoadData();
        if (_db == null) return;
        StartCoroutine(ScrollOpenAnimation());
    }

    // ═══════════════════════════════════════════════════════════
    //  JSON Yüklə — Level-ə Görə
    // ═══════════════════════════════════════════════════════════

    private void LoadData()
    {
        //string jsonPath = $"{jsonFolderPath}/AncientScrolls_Level{_currentLevel}";
        //TextAsset asset = Resources.Load<TextAsset>(jsonPath);

        //if (asset == null)
        //{
        //    Debug.LogError($"[AncientScrolls] JSON tapılmadı: {jsonPath}");
        //    return;
        //}
       
        _db = JsonUtility.FromJson<AncientScrollsDatabase>(ancientScrollsJson.text);

        if (_db == null || _db.stories == null || _db.stories.Count == 0)
            Debug.LogError("[AncientScrolls] JSON boşdur və ya xətalıdır!");
        else
            Debug.Log($"[AncientScrolls] Level {_currentLevel} yükləndi. " +
                      $"{_db.stories.Count} story.");
    }

    // ═══════════════════════════════════════════════════════════
    //  Açılış Animasiyası
    // ═══════════════════════════════════════════════════════════

    private IEnumerator ScrollOpenAnimation()
    {
        //if (sealedScrollObj != null) sealedScrollObj.SetActive(true);

        //yield return new WaitForSeconds(0.4f);

        //// Möhür titrəyir
        //if (sealImage != null)
        //{
        //    sealImage.transform.DOPunchScale(Vector3.one * 0.15f, 0.4f, 5, 0.5f);
        //    yield return new WaitForSeconds(0.5f);
        //}

        //// Möhür yox olur
        //if (sealImage != null)
        //{
        //    sealImage.DOFade(0, 0.3f);
        //    yield return new WaitForSeconds(0.35f);
        //}

        //if (sealedScrollObj != null) sealedScrollObj.SetActive(false);

        //// Fırlanma açılır (scaleY: 0 → 1)
        //if (scrollRect != null)
        //{
        //    scrollRect.localScale = new Vector3(1f, 0f, 1f);
        //    scrollRect.gameObject.SetActive(true);
        //    scrollRect.DOScaleY(1f, scrollOpenDuration).SetEase(Ease.OutBack);
        //}

        //yield return new WaitForSeconds(scrollOpenDuration * 0.6f);

        //if (scrollCanvas != null)
        //    scrollCanvas.DOFade(1f, 0.4f);
        yield return new WaitForSeconds(1f);

        startAnimator.SetTrigger("Start");
        StartsparkleEffect.Play();
        yield return new WaitForSeconds(4f);
        GamePanel.SetActive(true);
        BeginStory();
    }

    // ═══════════════════════════════════════════════════════════
    //  Story Axımı
    // ═══════════════════════════════════════════════════════════

    private void BeginStory()
    {
        _lineIndex = 0;
        questionPanel.SetActive(false);
        storyPanel.SetActive(true);
        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        AncientScrollsLine line = CurrentLine;

        // VO (Səsi animasiya ilə eyni vaxtda başla)
        PlayVO(line.audio);

        // Sequence yaradırıq ki, hər şey ardıcıl və eyni vaxtda işləsin
        Sequence revealSeq = DOTween.Sequence();

        // 1. Köhnə şəkli və mətni sürətlə fade out et (gizlət)
        revealSeq.Append(storyImage.DOFade(0, 0.5f));
        revealSeq.Join(storyText.DOFade(0, 0.5f));

        // 2. Gizlənəndən dərhal sonra dataları (şəkil və mətn) dəyiş
        revealSeq.AppendCallback(() =>
        {
            Sprite spr = Resources.Load<Sprite>(line.image);
            if (spr != null) storyImage.sprite = spr;
            else Debug.LogWarning($"[AncientScrolls] Şəkil yox: {line.image}");

            storyText.text = line.text;

            // Şəkil yenilənən kimi parıltı (Particle) effektini işə sal
            if (sparkleEffect != null)
            {
                sparkleEffect.Stop(); // Əvvəl dayandır ki, yenidən tam başlaya bilsin
                sparkleEffect.Play();
            }
        });

        // 3. Yeni şəkli və mətni yavaş-yavaş (revealDuration qədər) fade in et
        revealSeq.Append(storyImage.DOFade(1, revealDuration).SetEase(Ease.InOutSine));
        revealSeq.Join(storyText.DOFade(1, revealDuration).SetEase(Ease.InOutSine));

        // Back düyməsinin görünməsi
        backButton.gameObject.SetActive(_lineIndex > 0);
    }

    private void OnNextClicked()
    {
        bool isLastLine = (_lineIndex >= CurrentStory.lines.Count - 1);

        if (isLastLine)
            ShowQuestion();
        else
        {
            _lineIndex++;
            ShowCurrentLine();
        }
    }

    private void OnBackClicked()
    {
        if (_lineIndex <= 0) return;
        _lineIndex--;
        ShowCurrentLine();
    }

    private void ReplayVO()
    {
        // Story-dədirsə cari sətrin VO-su, sual-dadırsa sualın VO-su
        if (storyPanel.activeSelf)
            PlayVO(CurrentLine.audio);
        else if (questionPanel.activeSelf)
            PlayVO(CurrentStory.question.audio);
    }

    // ═══════════════════════════════════════════════════════════
    //  Sual Paneli
    // ═══════════════════════════════════════════════════════════

    private void ShowQuestion()
    {
        voAudioSource.Stop();
        storyPanel.SetActive(false);
        questionPanel.SetActive(true);

        AncientScrollsQuestion q = CurrentStory.question;

        // Sual şəkli (Question 1.png)
        if (!string.IsNullOrEmpty(q.image))
        {
            Sprite qSpr = Resources.Load<Sprite>(q.image);
            if (questionImage != null && qSpr != null)
                questionImage.sprite = qSpr;
        }

        questionText.text = q.text;
        PlayVO(q.audio);

        // Seçimləri qarışdır
        List<AncientScrollsOption> opts = new List<AncientScrollsOption>(q.options);
        Shuffle(opts);

        SetupOption(option1Button, option1Text, opts[0]);
        SetupOption(option2Button, option2Text, opts[1]);
    }

    private void SetupOption(Button btn, TextMeshProUGUI label, AncientScrollsOption opt)
    {
        label.text = opt.text;
        btn.interactable = true;
        btn.image.color = Color.white;
        btn.onClick.RemoveAllListeners();
        bool correct = opt.is_correct;
        btn.onClick.AddListener(() => OnOptionSelected(btn, correct));
    }

    private void OnOptionSelected(Button pressed, bool isCorrect)
    {
        option1Button.interactable = false;
        option2Button.interactable = false;
        voAudioSource.Stop();

        if (isCorrect)
            StartCoroutine(CorrectAnswerRoutine(pressed));
        else
            StartCoroutine(WrongAnswerRoutine(pressed));
    }

    private IEnumerator CorrectAnswerRoutine(Button pressed)
    {
        pressed.image.DOColor(new Color(0.4f, 0.85f, 0.4f), 0.25f);
        pressed.transform.DOPunchScale(Vector3.one * 0.15f, 0.4f, 5, 0.5f);

        //lampyAnimator?.SetTrigger(AnimHappy);
        //PlayLampyClip(lampyHappyClips);
        PlayMikaCorrect();
        PlaySFX(correctSFX);

        yield return new WaitForSeconds(1.4f);

        pressed.image.DOColor(Color.white, 0.15f);

        // Növbəti story varmı?
        _storyIndex++;
        if (_storyIndex >= _db.stories.Count)
        {
            // Bütün storylər bitdi → level-i artır, token ver
            AdvanceLevel();
            StartCoroutine(TokenObtainedSequence());
        }
        else
        {
            BeginStory();
        }
    }

    private IEnumerator WrongAnswerRoutine(Button pressed)
    {
        pressed.image.DOColor(new Color(0.9f, 0.35f, 0.35f), 0.25f);
        pressed.transform.DOShakePosition(0.35f, 8f, 18, 90f, false, true);

        HighlightCorrectOption();

        //lampyAnimator?.SetTrigger(AnimSad);
        //PlayLampyClip(lampySadClips);
        PlayMikaIncorrect();
        //PlaySFX(wrongSFX);

        yield return new WaitForSeconds(2f);

        pressed.image.DOColor(Color.white, 0.15f);
        ShowQuestion();   // eyni sualı yenidən göstər
    }

    private void HighlightCorrectOption()
    {
        // Düzgün seçimi göstər
        AncientScrollsQuestion q = CurrentStory.question;
        foreach (var o in q.options)
        {
            if (!o.is_correct) continue;
            if (option1Text.text == o.text)
                option1Button.image.DOColor(new Color(0.4f, 0.85f, 0.4f), 0.25f);
            else
                option2Button.image.DOColor(new Color(0.4f, 0.85f, 0.4f), 0.25f);
            break;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  Level İrəliləmə
    // ═══════════════════════════════════════════════════════════

    private void AdvanceLevel()
    {
        int levelIndex = _currentLevel - 1;   // 0-based

        // Token yalnız bir dəfə
        EnsureArray(ref _gameData.ancientScrollsLevelsDone, levelIndex + 1);

        if (!_gameData.ancientScrollsLevelsDone[levelIndex])
        {
            _gameData.ancientScrollsLevelsDone[levelIndex] = true;
            //_gameData.tokens++;
            Debug.Log("Toekn 2");

            Debug.Log($"[AncientScrolls] Level {_currentLevel} token qazanıldı.");
        }
        else
        {
            Debug.Log($"[AncientScrolls] Level {_currentLevel} token artıq qazanılıb.");
        }

        // Level-i artır (növbəti dəfə yeni JSON yüklənəcək)
        _gameData.ancientScrollsLevel = _currentLevel + 1;
        SaveSystem.Save(_gameData);
    }

    private static void EnsureArray(ref bool[] arr, int minSize)
    {
        if (arr == null) { arr = new bool[minSize]; return; }
        if (arr.Length >= minSize) return;
        bool[] n = new bool[minSize];
        System.Array.Copy(arr, n, arr.Length);
        arr = n;
    }

    // ═══════════════════════════════════════════════════════════
    //  Token Sequence — CallingHorn ilə eyni axım
    // ═══════════════════════════════════════════════════════════

    private IEnumerator TokenObtainedSequence()
    {
        questionPanel.SetActive(false);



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

        if (PlayerPrefs.GetInt("AmcientCompleted", 0) == 0)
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
            Debug.Log("Toekn 1");
            _gameData.tokens++;
            SaveSystem.Save(_gameData);
            PlayerPrefs.SetInt("OracleCompleted", 1);
            PlayerPrefs.Save();
        }

        if (tokenSign != null) tokenSign.SetActive(false);

        StartCoroutine(ReturnToMapRoutine());
    }

    private IEnumerator ReturnToMapRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        if (blurOverlay != null)
            blurOverlay.DOFade(0, 0.3f).OnComplete(() =>
                GameManager.Instance.OpenScene((int)Scenes.MAP));
        else
            GameManager.Instance.OpenScene((int)Scenes.MAP);
    }

    // ═══════════════════════════════════════════════════════════
    //  Audio Yardımçıları
    // ═══════════════════════════════════════════════════════════

    private void PlayVO(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        string clean = System.IO.Path.ChangeExtension(path, null);
        AudioClip clip = Resources.Load<AudioClip>(clean);
        if (clip == null) { Debug.LogWarning($"[AncientScrolls] Audio yox: {clean}"); return; }
        voAudioSource.Stop();
        voAudioSource.clip = clip;
        voAudioSource.Play();
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null) return;
        sfxAudioSource.PlayOneShot(clip);
    }

    private void PlayMikaCorrect()
    {
        if (mikaFeedbackSource == null || mikaCorrectClips == null
            || mikaCorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(
            mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)]);
    }

    private void PlayMikaIncorrect()
    {
        if (mikaFeedbackSource == null || mikaIncorrectClips == null
            || mikaIncorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(
            mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);
    }

    private void PlayLampyClip(AudioClip[] clips)
    {
        //if (lampyAudioSource == null || clips == null || clips.Length == 0) return;
        //lampyAudioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}