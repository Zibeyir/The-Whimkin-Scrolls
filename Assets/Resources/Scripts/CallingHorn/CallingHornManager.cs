using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  CallingHornManager.cs
//  "The Calling Horn" minigame-nin əsas idarəçisi.
//
//  AXIM:
//   1. Mika tutorial dialogu (DialogueKey.HornStart — birinci dəfə)
//   2. Hər phraze üçün:
//       a) Horn audio-nu çal  (Step 1)
//       b) "Speak" düyməsini gözlə → Meta Voice analizi
//       c) Düzgün → audio replay → Step 2-yə keç
//       d) Yanlış → "try again" → geri Step 1-ə
//       e) 3 şəkil göstər → seç
//       f) Feedback → növbəti phraze
//   3. 5 düzgün cavab → Token of Knowledge
//
//  MÖVCUD KODLARA TƏSİR YOXdur.
//  DialogueKey.HornStart və hasSeenHornIntro artıq DialogueManager-dədir.
// ─────────────────────────────────────────────────────────────

public class CallingHornManager : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════
    //  Inspector Bağlantıları
    // ═══════════════════════════════════════════════════════════

    [Header("━━ Data ━━")]
    [Tooltip("The_Calling_Horn.json faylını bura sürüklə (TextAsset).")]
    public TextAsset callingHornJson;

    [Header("━━ Horn Audio ━━")]
    public AudioSource hornAudioSource;          // Phrase audio-su
    public AudioSource sfxAudioSource;           // SFX (try again, correct, wrong)
    public AudioClip tryAgainClip;
    public AudioClip correctAnswerClip;
    public AudioClip wrongAnswerClip;

    [Header("━━ Mika Feedback ━━")]
    public AudioSource mikaFeedbackSource;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;

    [Header("━━ Horn Görünüşü ━━")]
    public Animator hornAnimator;          // Horn'un özü
    public GameObject waveAnim1;            // SW1
    public GameObject waveAnim2;            // SW2
    public GameObject waveAnim3;            // SW3

    [Header("━━ Speak Düyməsi ━━")]
    public SpeakButtonHandler speakButton;
    public Button replayHornButton;         // Horn-u yenidən çal

    [Header("━━ Şəkil Seçimi ━━")]
    public GameObject imageChoicesPanel;
    public ImageOptionUI imageOption1;
    public ImageOptionUI imageOption2;
    public ImageOptionUI imageOption3;

    [Header("━━ Progress UI ━━")]
    [Tooltip("5 rune / ulduz — düzgün hər cavabdan sonra açılır.")]
    public List<GameObject> progressRunes;

    [Header("━━ Token Sequence UI ━━")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;
    public CanvasGroup blurOverlay;

    [Header("━━ Lampy ━━")]
    [Tooltip("Lampy'nin Animator-u — Happy / Sad triggerləri.")]
    public Animator lampyAnimator;
    public AudioSource lampyAudioSource;
    public AudioClip[] lampyHappyClips;
    public AudioClip[] lampySadClips;
    public Button lampyHintButton;    // Lampy üzərinə basıldıqda hint verir


    [Header("━━ Mika Hint ━━")]
    [Tooltip("Lampy hint göstərdikdə doğru şəklin üzərindəki pozisiyası.")]
    public Transform lampyHintPosition;
    public int maxHintsPerRound = 2;

    [Header("━━ Ayarlar ━━")]
    public int phrasesPerRound = 5;

    [Tooltip("Hər sözdən minimum neçə hərf eyni olmalıdır. 1 = bir hərf kifayət edir.")]
    [Range(1, 10)]
    public int minSharedCharsPerWord = 1;

    [Tooltip("Bütün cümlə üzrə ortaq hərflərin MIN faizi. 0.4 = 40% hərf uyğunolsa keçir.")]
    [Range(0f, 1f)]
    public float overallCharRatio = 0.40f;

    [Tooltip("Yanlış cavabdan sonra düzgün şəkli neçə saniyə göstər.")]
    public float wrongAnswerShowDuration = 2f;


    // ═══════════════════════════════════════════════════════════
    //  Private Dəyişənlər
    // ═══════════════════════════════════════════════════════════

    private CallingHornDatabase _db;
    private List<CallingHornItemData> _roundItems = new List<CallingHornItemData>();
    private PlayerData _gameData;

    private int _currentIndex = 0;
    private int _correctCount = 0;
    private int _hintsUsed = 0;
    private bool _step1Done = false;   // pronunciation keçdi mi?
    private bool _roundFinished = false;

   

    private CallingHornItemData CurrentItem => _roundItems[_currentIndex];

    // ─── Lampy Animator hash-ları ─────────────────────────────
    private static readonly int AnimHappy = Animator.StringToHash("Happy");
    private static readonly int AnimSad = Animator.StringToHash("Sad");
    private static readonly int AnimIdle = Animator.StringToHash("Idle");
    private static readonly int HornPlay = Animator.StringToHash("Play");   // Horn dalğa anim.

    // ═══════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ═══════════════════════════════════════════════════════════

    private void Start()
    {
        _gameData = SaveSystem.Load();

        // UI-ı gizlət
        imageChoicesPanel.SetActive(false);
        SetWaveAnimations(false);
        ResetProgressRunes();

        if (tokenSign != null) tokenSign.SetActive(false);
        if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        if (blurOverlay != null) { blurOverlay.alpha = 0; blurOverlay.gameObject.SetActive(false); }

        // Speak düyməsini deaktiv et — tutorial bitənə qədər
        speakButton.SetEnabled(false);
        replayHornButton.interactable = false;

        // SpeakButton event-lərini qoşaq
        speakButton.OnTranscriptionReceived += OnTranscriptionReceived;
        speakButton.OnRecordingError += OnRecordingError;

        // Replay düyməsi
        replayHornButton.onClick.AddListener(ReplayHornAudio);

        // Token collect düyməsi
        if (tokenCollectButton != null)
            tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // Lampy hint düyməsi
        if (lampyHintButton != null)
            lampyHintButton.onClick.AddListener(OnHintRequested);

        // ── Mika Tutorial Dialogu ──────────────────────────────
        DialogueManager.Instance.OnDialogueEnded = OnTutorialComplete;
        DialogueManager.Instance.StartDialogue("CH_1", DialogueKey.HornStart);
    }

    private void OnDestroy()
    {
        // Event sızıntısını önlə
        if (speakButton != null)
        {
            speakButton.OnTranscriptionReceived -= OnTranscriptionReceived;
            speakButton.OnRecordingError -= OnRecordingError;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  İniciallaşdırma
    // ═══════════════════════════════════════════════════════════

    private void OnTutorialComplete()
    {
        LoadData();
        PrepareRound();
        StartCoroutine(BeginPhraseRoutine());
    }

    private void LoadData()
    {
        _db = JsonUtility.FromJson<CallingHornDatabase>(callingHornJson.text);
        if (_db == null || _db.items == null || _db.items.Count == 0)
        {
            Debug.LogError("[CallingHorn] JSON yüklənmədi və ya boşdur!");
            return;
        }
        Debug.Log($"[CallingHorn] {_db.items.Count} phrase yükləndi. Level: {_db.level}");
    }

    private void PrepareRound()
    {
        // Hər round üçün siyahını qarışdır, ilk phrasesPerRound-u götür
        _roundItems.Clear();
        _correctCount = 0;
        _currentIndex = 0;
        _hintsUsed = 0;
        _roundFinished = false;
        _step1Done = false;

        List<CallingHornItemData> pool = new List<CallingHornItemData>(_db.items);
        Shuffle(pool);

        int take = Mathf.Min(phrasesPerRound, pool.Count);
        for (int i = 0; i < take; i++)
            _roundItems.Add(pool[i]);

        ResetProgressRunes();
    }

    // ═══════════════════════════════════════════════════════════
    //  Step 1 — Dinlə & Danış
    // ═══════════════════════════════════════════════════════════

    private IEnumerator BeginPhraseRoutine()
    {
        _step1Done = false;
        imageChoicesPanel.SetActive(false);
        speakButton.SetEnabled(false);
        replayHornButton.interactable = false;

        // 0.5 san gözlə sonra horn-u çal
        yield return new WaitForSeconds(0.5f);

        PlayHornAudio();

        // Ses bitəndən sonra "Speak" düyməsini aktiv et
        yield return new WaitUntil(() =>
            hornAudioSource.clip != null && !hornAudioSource.isPlaying);

        // Kiçik boşluq
        yield return new WaitForSeconds(0.3f);

        speakButton.SetEnabled(true);
        replayHornButton.interactable = true;
    }

    // ── Horn Audio Çal ─────────────────────────────────────────
    private void PlayHornAudio()
    {
        AudioClip clip = LoadAudioClip(CurrentItem.audio);
        if (clip == null)
        {
            Debug.LogWarning($"[CallingHorn] Audio tapılmadı: {CurrentItem.audio}");
            return;
        }

        hornAudioSource.clip = clip;
        hornAudioSource.Play();
        SetWaveAnimations(true);
        //hornAnimator?.SetTrigger(HornPlay);

        // Audio bitəndə dalğaları söndür
        StartCoroutine(DisableWavesWhenDone());
    }

    private void ReplayHornAudio()
    {
        if (hornAudioSource.isPlaying) hornAudioSource.Stop();
        PlayHornAudio();
    }

    private IEnumerator DisableWavesWhenDone()
    {
        yield return new WaitUntil(() => !hornAudioSource.isPlaying);
        SetWaveAnimations(false);
    }

    private void SetWaveAnimations(bool state)
    {
        if (!state)
        {
            if (waveAnim1) waveAnim1.SetActive(false);
            if (waveAnim2) waveAnim2.SetActive(false);
            if (waveAnim3) waveAnim3.SetActive(false);
            return;
        }

        // Ardıcıl yandır: Sw1 → Sw2 → Sw3 → Sw1 → ... (horn çalanda loop edir)
        if (waveAnim1) waveAnim1.SetActive(false);
        if (waveAnim2) waveAnim2.SetActive(false);
        if (waveAnim3) waveAnim3.SetActive(false);

        float step = 0.4f; // hər dalğa arasındakı gecikmə (saniyə)

        DOVirtual.DelayedCall(1f, () => { if (waveAnim1) waveAnim1.SetActive(true); });
        DOVirtual.DelayedCall(step, () => {
            if (waveAnim1) waveAnim1.SetActive(false);
            if (waveAnim2) waveAnim2.SetActive(true);
        });
        DOVirtual.DelayedCall(step * 2f, () => {
            if (waveAnim2) waveAnim2.SetActive(false);
            if (waveAnim3) waveAnim3.SetActive(true);
        });
        DOVirtual.DelayedCall(step * 3f, () => {
            if (waveAnim3) waveAnim3.SetActive(false);
            if (waveAnim1) waveAnim1.SetActive(true);
        });
        DOVirtual.DelayedCall(step * 4f, () => {
            if (waveAnim1) waveAnim1.SetActive(false);
            if (waveAnim2) waveAnim2.SetActive(true);
        });
        DOVirtual.DelayedCall(step * 5f, () => {
            if (waveAnim2) waveAnim2.SetActive(false);
            if (waveAnim3) waveAnim3.SetActive(true);
        });
        DOVirtual.DelayedCall(step * 6f, () => { if (waveAnim3) waveAnim3.SetActive(false); });
    }
    // ═══════════════════════════════════════════════════════════
    //  Pronunciation Yoxlama (Meta Voice SDK cavabı)
    // ═══════════════════════════════════════════════════════════

    private void OnTranscriptionReceived(string transcription)
    {
        // Fallback rejimi
        if (transcription == "__FALLBACK_OK__")
        {
            ProceedToStep2();
            return;
        }
        Debug.Log($"[CallingHorn] 🎤 Oyunçu dedi: \"{transcription}\"");
        Debug.Log($"[CallingHorn] 🎯 Gözlənilən : \"{CurrentItem.sentence}\"");
        bool correct = IsPronunciationCorrect(transcription, CurrentItem.sentence);

        if (correct)
        {
            // Yazdırılanı replay et (GDD tələbi: "phrase re-played")
            speakButton.SetEnabled(false);
            replayHornButton.interactable = false;
            StartCoroutine(CorrectPronunciationRoutine());
        }
        else
        {
            // Yanlış telaffuz — "try again" sound
            PlaySFX(tryAgainClip);
            // Düyməni qısa müddətə deaktiv et, sonra yenidən cəhd etsin
            StartCoroutine(TryAgainRoutine());
        }
    }

    private void OnRecordingError(string message)
    {
        Debug.LogWarning($"[CallingHorn] Səs xətası: {message}");
        PlaySFX(tryAgainClip);
        StartCoroutine(TryAgainRoutine());
    }

    private IEnumerator CorrectPronunciationRoutine()
    {
        // Orijinal audio-nu yenidən çal (GDD: "phrase re-played")
        PlayHornAudio();
        yield return new WaitUntil(() => !hornAudioSource.isPlaying);
        yield return new WaitForSeconds(0.2f);
        ProceedToStep2();
    }

    private IEnumerator TryAgainRoutine()
    {
        speakButton.SetEnabled(false);
        yield return new WaitForSeconds(1.2f);
        speakButton.SetEnabled(true);
    }

    // ── Pronunciation Match — Hərf Sayı Müqayisəsi ──────────
    //
    // Hər gözlənilən söz üçün:
    //   → transkripsiyada ən yaxın sözü tap
    //   → "yaxın" = ortaq hərflərin sayı / uzun sözün uzunluğu
    //   → Bu nisbət >= charMatchThreshold olarsa söz düzgün sayılır
    //
    // Nümunə (charMatchThreshold = 0.5):
    //   "happy" vs "happi" → h,a,p,p ortaq = 4, max uzunluq = 5 → 0.80 → KEÇƏR ✓
    //   "mika"  vs "meeka" → m,k,a ortaq = 3, max = 5           → 0.60 → KEÇƏR ✓
    //   "mika"  vs "dog"   → ortaq = 0, max = 4                 → 0.00 → KEÇMƏZ ✗
    //   "wolves" vs "wolfs"→ w,o,l,s ortaq = 4, max = 6         → 0.67 → KEÇƏR ✓
    //
    // Bütün sözlərin ortalama nisbəti >= charMatchThreshold → cümlə keçir.
    // (Söz sayı fərqi varsa, hər əlavə söz cəzalandırılmır — yalnız uyğun tapılanlar sayılır.)


    private bool IsPronunciationCorrect(string transcription, string expected)
    {
        string t = Normalize(transcription);
        string e = Normalize(expected);

        if (t == e) return true;

        string[] expWords = e.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        string[] gotWords = t.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);

        if (expWords.Length == 0 || gotWords.Length == 0) return false;

        bool allWordsPass = true;
        int totalShared = 0;

        foreach (string expW in expWords)
        {
            int bestShared = 0;
            string bestMatch = "";

            foreach (string gotW in gotWords)
            {
                int s = SharedCharCount(expW, gotW);
                if (s > bestShared) { bestShared = s; bestMatch = gotW; }
            }

            totalShared += bestShared;
            bool wordPass = bestShared >= minSharedCharsPerWord;
            if (!wordPass) allWordsPass = false;

            Debug.Log($"[CallingHorn] '{expW}' ↔ '{bestMatch}' → {bestShared} ortaq hərf (lazım:{minSharedCharsPerWord}) {(wordPass ? "✓" : "✗")}");
        }

        int totalExpChars = 0;
        foreach (string w in expWords) totalExpChars += w.Length;

        float ratio = totalExpChars > 0 ? (float)totalShared / totalExpChars : 0f;
        bool ratioPass = ratio >= overallCharRatio;

        Debug.Log($"[CallingHorn] Ümumi faiz: {ratio:P0} (lazım:{overallCharRatio:P0}) {(ratioPass ? "✓" : "✗")}");
        Debug.Log($"[CallingHorn] Nəticə → {(allWordsPass && ratioPass ? "KEÇER ✓" : "KEÇMEZ ✗")}");
        return allWordsPass && ratioPass;
    }
    // Ortaq hərf sayı (multiset kəsiş) / max(len(a), len(b))
    // "happy" vs "happi": h=1,a=1,p=2,y=1 ∩ h=1,a=1,p=2,i=1 → h+a+p+p=4 / 5 = 0.80
    private static int SharedCharCount(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;

        var freqA = new Dictionary<char, int>();
        foreach (char c in a)
            freqA[c] = freqA.ContainsKey(c) ? freqA[c] + 1 : 1;

        var freqB = new Dictionary<char, int>();
        foreach (char c in b)
            freqB[c] = freqB.ContainsKey(c) ? freqB[c] + 1 : 1;

        int shared = 0;
        foreach (var kv in freqA)
            if (freqB.ContainsKey(kv.Key))
                shared += Mathf.Min(kv.Value, freqB[kv.Key]);
        return shared;
    }

    private static string Normalize(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        input = input.ToLowerInvariant().Trim();
        var sb = new System.Text.StringBuilder();
        foreach (char c in input)
            if (char.IsLetterOrDigit(c) || c == ' ')
                sb.Append(c);
        return sb.ToString().Trim();
    }

    // ═══════════════════════════════════════════════════════════
    //  Step 2 — Şəkil Seçimi
    // ═══════════════════════════════════════════════════════════

    private void ProceedToStep2()
    {
        _step1Done = true;
        speakButton.SetEnabled(false);
        replayHornButton.interactable = false;

        LoadAndShowImages();
        imageChoicesPanel.SetActive(true);
    }

    private void LoadAndShowImages()
    {
        // Şəkilləri qarışdır (düzgün cavabın yeri hər dəfə fərqli olsun)
        List<CallingHornImageData> imgs = new List<CallingHornImageData>(CurrentItem.images);
        Shuffle(imgs);

        ImageOptionUI[] options = { imageOption1, imageOption2, imageOption3 };

        for (int i = 0; i < options.Length && i < imgs.Count; i++)
        {
            CallingHornImageData imgData = imgs[i];
            Sprite sprite = LoadSprite(imgData.file);
            bool isCorrect = imgData.is_correct;
            // Callback signature: (ImageOptionUI sender, bool isCorrect)
            options[i].Setup(sprite, isCorrect, OnImageSelected);
        }
    }

    // Callback-də hansı button-un basıldığını da bilirik
    private void OnImageSelected(ImageOptionUI sender, bool isCorrect)
    {
        // Bütün buttonları deaktiv et (çift basış önlə)
        imageOption1.SetInteractable(false);
        imageOption2.SetInteractable(false);
        imageOption3.SetInteractable(false);

        if (isCorrect)
            StartCoroutine(CorrectImageRoutine(sender));
        else
            StartCoroutine(WrongImageRoutine(sender));
    }

    // ── Düzgün Seçim ──────────────────────────────────────────
    private IEnumerator CorrectImageRoutine(ImageOptionUI selected)
    {
        selected.ShowCorrect();

        // Lampy şad
        lampyAnimator?.SetTrigger(AnimHappy);
        PlayLampyClip(lampyHappyClips);

        // Mika feedback
        PlayMikaCorrect();

        // Fanfare SFX
        PlaySFX(correctAnswerClip);

        // Progress rune yandır
        _correctCount++;
        LightProgressRune(_correctCount - 1);

        yield return new WaitForSeconds(1.5f);

        // Növbəti phrase və ya round sonu?
        _currentIndex++;
        if (_currentIndex >= _roundItems.Count || _correctCount >= phrasesPerRound)
            StartCoroutine(TokenObtainedSequence());
        else
            StartCoroutine(BeginPhraseRoutine());
    }

    // ── Yanlış Seçim ──────────────────────────────────────────
    private IEnumerator WrongImageRoutine(ImageOptionUI selected)
    {
        // Yanlış basılan button-u işarələ
        selected.ShowWrong();

        // Düzgün cavabı işıqlandır
        foreach (ImageOptionUI opt in GetAllOptions())
            if (opt != selected && opt.IsCorrect)
                opt.HighlightAsAnswer();

        // Lampy kədərli
        lampyAnimator?.SetTrigger(AnimSad);
        PlayLampyClip(lampySadClips);

        // Mika feedback
        PlayMikaIncorrect();

        // Düzəlmə SFX
        PlaySFX(wrongAnswerClip);

        // Düzgün cavabı 2 saniyə göstər
        yield return new WaitForSeconds(wrongAnswerShowDuration);

        // Eyni phrase yenidən — Step 1-dən başla
        StartCoroutine(BeginPhraseRoutine());
    }

    private List<ImageOptionUI> GetAllOptions()
    {
        return new List<ImageOptionUI> { imageOption1, imageOption2, imageOption3 };
    }

    // ═══════════════════════════════════════════════════════════
    //  Round Tamamlandı → Token Sequence (OracleCardsManager ilə eyni axım)
    // ═══════════════════════════════════════════════════════════

    private IEnumerator TokenObtainedSequence()
    {
        _roundFinished = true;

        // Şəkil panelini gizlət
        imageChoicesPanel.SetActive(false);

        // Blur overlay
        if (blurOverlay != null)
        {
            blurOverlay.gameObject.SetActive(true);
            blurOverlay.DOFade(1, 0.8f);
        }

        yield return new WaitForSeconds(0.8f);

        // Token got səsi
        if (mikaFeedbackSource != null && tokenGotClip != null)
            mikaFeedbackSource.PlayOneShot(tokenGotClip);

        if (tokenSign != null) tokenSign.SetActive(true);

        // Token icon — yalnız ilk dəfə qazanılıbsa göstər
        bool alreadyEarned = PlayerPrefs.GetInt("CallingHornCompleted", 0) == 1;

        if (!alreadyEarned)
        {
            if (tokenIcon != null)
            {
                tokenIcon.gameObject.SetActive(true);
                tokenIcon.DOScale(1.2f, 0.6f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
            }
        }
        else
        {
            // Artıq qazanılıb — ikonu gizlət (yenidən götürülmür)
            if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        }
    }

    private void OnTokenCollected()
    {
        if (mikaFeedbackSource != null && tokenTouchClip != null)
            mikaFeedbackSource.PlayOneShot(tokenTouchClip);

        if (tokenIcon != null) tokenIcon.DOKill();

        // Tokeni yalnız bir dəfə qaz
        if (PlayerPrefs.GetInt("CallingHornCompleted", 0) == 0)
        {
            _gameData.tokens++;
            SaveSystem.Save(_gameData);
            PlayerPrefs.SetInt("CallingHornCompleted", 1);
            PlayerPrefs.Save();
            Debug.Log("[CallingHorn] Token qazanıldı və saxlanıldı.");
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
    //  Lampy Hint Sistemi
    // ═══════════════════════════════════════════════════════════

    public void OnHintRequested()
    {
        if (!_step1Done) return;              // Step 2-dədirsəmi?
        if (!imageChoicesPanel.activeSelf) return;
        if (_hintsUsed >= maxHintsPerRound) return;

        _hintsUsed++;

        // Lampy şad animasiya + səs
        lampyAnimator?.SetTrigger(AnimHappy);
        PlayLampyClip(lampyHappyClips);

        // Lampy-ni düzgün şəkilin üzərinə uçur
        if (lampyAnimator != null && lampyHintPosition != null)
        {
            lampyAnimator.transform.DOMove(lampyHintPosition.position, 0.6f)
                .SetEase(Ease.OutQuad);
        }

        // Düzgün option-u 2 dəfə yanıb-sönən yaşıl rənglə göstər
        foreach (ImageOptionUI opt in GetAllOptions())
        {
            if (opt.IsCorrect)
            {
                // Orijinal ölçünü yadda saxlayırıq
                Vector3 originalScale = opt.transform.localScale;

                // Hint effekti: Ölçünü 1.2 qatına (və ya istəsən 1.5f) qaldırırıq
                // "2 dəfə" dediyin üçün SetLoops(4) istifadə edirik (2 böyümə + 2 balacalanma)
                opt.transform.DOScale(originalScale * 1.2f, 0.4f)
                    .SetEase(Ease.InOutQuad) // Səlis (smooth) keçid üçün
                    .SetLoops(4, LoopType.Yoyo) // Böyü-balacala ardıcıllığını təmin edir
                    .OnComplete(() => opt.transform.localScale = originalScale); // Tam bitəndə ölçünü sıfırlayırıq

                break;
            }
        }

        Debug.Log($"[CallingHorn] Hint: {_hintsUsed}/{maxHintsPerRound}");
    }

    // ═══════════════════════════════════════════════════════════
    //  Progress Runes
    // ═══════════════════════════════════════════════════════════

    private void ResetProgressRunes()
    {
        //if (progressRunes == null) return;
        //foreach (var rune in progressRunes)
        //    if (rune != null) rune.SetActive(false);
    }

    private void LightProgressRune(int index)
    {
        //if (progressRunes == null || index < 0 || index >= progressRunes.Count) return;
        //if (progressRunes[index] != null)
        //{
        //    progressRunes[index].SetActive(true);
        //    progressRunes[index].transform
        //        .DOPunchScale(Vector3.one * 0.3f, 0.4f, 5, 0.5f);
        //}
    }

    // ═══════════════════════════════════════════════════════════
    //  Yardımçı Metodlar
    // ═══════════════════════════════════════════════════════════

    private void PlaySFX(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null) return;
        sfxAudioSource.PlayOneShot(clip);
    }

    private void PlayMikaCorrect()
    {
        if (mikaFeedbackSource == null || mikaCorrectClips == null || mikaCorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)]);
    }

    private void PlayMikaIncorrect()
    {
        if (mikaFeedbackSource == null || mikaIncorrectClips == null || mikaIncorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);
    }

    private void PlayLampyClip(AudioClip[] clips)
    {
        if (lampyAudioSource == null || clips == null || clips.Length == 0) return;
        lampyAudioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }

    // JSON-da "The Calling Horn/Level1/I am Mika.mp3"
    // Resources.Load üçün extension-sız lazımdır.
    private AudioClip LoadAudioClip(string path)
    {
        string cleanPath = System.IO.Path.ChangeExtension(path, null); // .mp3 sil
        return Resources.Load<AudioClip>(cleanPath);
    }

    // JSON-da "The Calling Horn/Level1/I am Mika T.png"
    private Sprite LoadSprite(string path)
    {
        string cleanPath = System.IO.Path.ChangeExtension(path, null); // .png sil
        return Resources.Load<Sprite>(cleanPath);
    }

    // Fisher-Yates shuffle
    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}