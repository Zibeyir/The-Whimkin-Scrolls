using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using DG.Tweening;
using System.Collections;

// ─────────────────────────────────────────────────────────────
//  MusicBoxManager.cs
//  "Music Box" minigame-nin əsas idarəçisi.
//  Üfüqi (Horizontal) oriyentasiyada işləyir.
//
//  Axım:
//    1. Səhnə açılır, Dialog başlayır.
//    2. Dialog bitəndə Karaoke videosu avtomatik başlayır.
//    3. UI: Pause/Play, Back, Settings düymələri aktivdir.
//    4. Video bitəndə Token Sequence işə düşür (əgər əvvəl alınmayıbsa).
// ─────────────────────────────────────────────────────────────

public class MusicBoxManager : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════
    //  Inspector Bağlantıları
    // ═══════════════════════════════════════════════════════════

    [Header("━━ Video & UI ━━")]
    public VideoPlayer karaokeVideoPlayer;
    public Button playPauseButton;


    [Tooltip("Play və Pause vəziyyətləri üçün ikonlar (PlayPause düyməsinin Image-i dəyişəcək)")]
    public Sprite playIcon;
    public Sprite pauseIcon;

    [Header("━━ Token Sequence UI (Horizontal) ━━")]
    public GameObject tokenSign;
    public RectTransform tokenIcon;
    public Button tokenCollectButton;
    public CanvasGroup blurOverlay;

    [Header("━━ Audio ━━")]
    public AudioSource mikaFeedbackSource;
    public AudioClip tokenGotClip;
    public AudioClip tokenTouchClip;

    [Header("━━ Background Music ━━")]
    [Tooltip("Music Box-un arxa plan musiqisi. Dialog zamanı səsi aşağı düşür.")]
    public AudioSource backgroundMusicSource;

    public GameObject TutorialVideoScreen; // Əgər tutorial video varsa, onu burada göstərəcəyik
    public VideoPlayer tutorialPlayer;
    // ═══════════════════════════════════════════════════════════
    //  Private Variables
    // ═══════════════════════════════════════════════════════════
    private PlayerData _gameData;
    private bool _isVideoFinished = false;
    private float _originalBGMVolume = 1f;

    // ═══════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ═══════════════════════════════════════════════════════════

    private void Start()
    {
        // Ekranı Horizontal (Landscape) etmək (Əgər avtomatik deyilsə)
        //Screen.orientation = ScreenOrientation.LandscapeLeft;

        _gameData = SaveSystem.Load();

        // Dialog zamanı BGM-i aşağı çəkmək üçün DialogueManager-ə öz AudioSource-unu ötür
        // (DialogueManager.backgroundMusic sahəsi Inspector-da bağlıdırsa avtomatik işləyir)
        // Lakin Music Box-un öz musiqisi varsa onu burada əl ilə idarə edirik:
        if (DialogueManager.Instance != null && backgroundMusicSource != null)
        {
            DialogueManager.Instance.backgroundMusic = backgroundMusicSource;
            _originalBGMVolume = backgroundMusicSource.volume;
        }

        // UI Başlanğıc vəziyyəti
        if (tokenSign != null) tokenSign.SetActive(false);
        if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        if (blurOverlay != null) { blurOverlay.alpha = 0; blurOverlay.gameObject.SetActive(false); }

        // Düymə dinləyiciləri (Listeners)
        playPauseButton.onClick.AddListener(TogglePlayPause);


        if (tokenCollectButton != null)
            tokenCollectButton.onClick.AddListener(OnTokenCollected);

        // Videonun bitməsini (loop point) izləmək üçün event
        karaokeVideoPlayer.loopPointReached += OnVideoEnd;

      
    }
    public void RotatePhone()
    {
        tutorialPlayer.Stop();
        TutorialVideoScreen.SetActive(false);
       
        // Dialog + başlanğıc
        DialogueManager.Instance.OnDialogueEnded = OnIntroComplete;
        DialogueManager.Instance.StartDialogue("MB_1", DialogueKey.MusicBoxStart); // Key-i öz sisteminə görə adlandırarsan
    }
    private void OnDestroy()
    {
        // Yaddaş sızmasının qarşısını almaq üçün event-i silirik
        karaokeVideoPlayer.loopPointReached -= OnVideoEnd;
    }

    private void OnIntroComplete()
    {
        // Dialog bitdi — BGM-i əvvəlki səviyyəyə qaytar
        if (backgroundMusicSource != null)
            backgroundMusicSource.DOFade(_originalBGMVolume, 0.5f);

        // Videonu başlat
        karaokeVideoPlayer.Play();
        UpdatePlayPauseIcon(true);
    }

    // ═══════════════════════════════════════════════════════════
    //  Düymə Məntiqləri (UI Controls)
    // ═══════════════════════════════════════════════════════════

    private void TogglePlayPause()
    {
        if (_isVideoFinished) return;

        if (karaokeVideoPlayer.isPlaying)
        {
            karaokeVideoPlayer.Pause();
            UpdatePlayPauseIcon(false);
        }
        else
        {
            karaokeVideoPlayer.Play();
            UpdatePlayPauseIcon(true);
        }
    }

    private void UpdatePlayPauseIcon(bool isPlaying)
    {
        if (playIcon != null && pauseIcon != null)
        {
            playPauseButton.image.sprite = isPlaying ? pauseIcon : playIcon;
        }
    }

    private void OnBackClicked()
    {
        // Xəritəyə və ya əsas menyuya qayıt
        GameManager.Instance.OpenScene((int)Scenes.MAP);
    }

    private void OnSettingsClicked()
    {
        // Settings panelini açmaq üçün (öz GameManager-ində necədirsə elə)
        // Məsələn: UIManager.Instance.OpenSettings();
        Debug.Log("Settings opened");
    }

    // ═══════════════════════════════════════════════════════════
    //  Video Sonu və Token Sistemi
    // ═══════════════════════════════════════════════════════════

    private void OnVideoEnd(VideoPlayer vp)
    {
        _isVideoFinished = true;
        UpdatePlayPauseIcon(false);

        AdvanceLevelAndGiveToken();
    }

    private void AdvanceLevelAndGiveToken()
    {
        // Əgər Music Box leveli əvvəl keçilməyibsə, Token ver (Cassandra-nın qeydi: "only get one token per level")
        if (!_gameData.musicBoxCompleted)
        {
            _gameData.musicBoxCompleted = true;
            _gameData.tokens++;
            SaveSystem.Save(_gameData);
            Debug.Log("[MusicBox] Token qazanıldı.");
        }
        else
        {
            Debug.Log("[MusicBox] Token artıq qazanılıb.");
        }

        StartCoroutine(TokenObtainedSequence());
    }

    private IEnumerator TokenObtainedSequence()
    {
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

        // PlayerPrefs və ya _gameData üzərindən yoxlayıb Token-i göstərmək
        // Cassandra deyir ki, 2-ci dəfə oynayanda token götürülməsin.
        if (PlayerPrefs.GetInt("MusicBoxCompletedFirstTime", 0) == 0)
        {
            PlayerPrefs.SetInt("MusicBoxCompletedFirstTime", 1);

            if (tokenIcon != null)
            {
                tokenIcon.gameObject.SetActive(true);
                tokenIcon.DOScale(1.2f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
        }
        else
        {
            // İkinci dəfədir, token şəkli görünməsin (sadəcə "Well Done" və ya bitiş ekranı)
            if (tokenIcon != null) tokenIcon.gameObject.SetActive(false);
        }
    }

    private void OnTokenCollected()
    {
        if (mikaFeedbackSource != null && tokenTouchClip != null)
            mikaFeedbackSource.PlayOneShot(tokenTouchClip);

        if (tokenIcon != null) tokenIcon.DOKill();
        if (tokenSign != null) tokenSign.SetActive(false);

        StartCoroutine(ReturnToMapRoutine());
    }

    private IEnumerator ReturnToMapRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        if (blurOverlay != null)
        {
            blurOverlay.DOFade(0, 0.3f).OnComplete(() =>
                GameManager.Instance.OpenScene((int)Scenes.MAP));
        }
        else
        {
            GameManager.Instance.OpenScene((int)Scenes.MAP);
        }
    }
}