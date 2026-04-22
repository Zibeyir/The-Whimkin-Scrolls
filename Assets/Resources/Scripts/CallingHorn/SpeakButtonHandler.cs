using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections;

// ─────────────────────────────────────────────────────────────
//  SpeakButtonHandler.cs
//  yasirkula/UnitySpeechToText plagini ilə işləyir.
//  Bas-saxla → səs yazılır → burax → nəticə gəlir.
//
//  Inspector-da:
//    • pulseImage  → Glow / dalğa Image (isteğe bağlı)
//  Heç bir Wit / Meta komponenti lazım deyil.
// ─────────────────────────────────────────────────────────────

[RequireComponent(typeof(Button))]
public class SpeakButtonHandler : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler,
    ISpeechToTextListener
{
    [Header("UI")]
    [SerializeField] private Image pulseImage;
    [SerializeField] private Color activeColor = new Color(0.3f, 1f, 0.4f, 1f);
    [SerializeField] private Color defaultColor = Color.white;

    [Header("Dil")]
    [Tooltip("Tanınacaq dil. Boş buraxsan cihazın default dili istifadə olunur.")]
    public string language = "en-US";

    // ── Events — CallingHornManager abunə olur ─────────────
    public System.Action<string> OnTranscriptionReceived;
    public System.Action OnRecordingStarted;
    public System.Action<string> OnRecordingError;

    // ── Fallback ───────────────────────────────────────────
    [Header("Fallback (Mikrofonsuz cihaz)")]
    [Tooltip("Avtomatik yoxlanır. Mikrofon yoxdursa tap-to-confirm rejimi açılır.")]
    public bool useFallbackMode = false;

    // ── Private state ──────────────────────────────────────
    private Button _button;
    private Tween _pulseTween;

    private bool _isEnabled = true;
    private bool _pointerHeld = false;
    private bool _sessionActive = false;
    private string _pendingResult = null;

    // ═══════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ═══════════════════════════════════════════════════════

    private void Awake()
    {
        _button = GetComponent<Button>();

        useFallbackMode = (Microphone.devices.Length == 0);

        if (useFallbackMode)
        {
            Debug.Log("[SpeakButton] Mikrofon tapılmadı — fallback aktiv.");
            return;
        }

        SpeechToText.Initialize(language);
        Debug.Log($"[SpeakButton] SpeechToText başladıldı. Dil: {language}");
    }

    private void Start()
    {
        if (useFallbackMode) return;

        // İcazəni əvvəlcədən al
        SpeechToText.RequestPermissionAsync(perm =>
        {
            if (perm != SpeechToText.Permission.Granted)
                Debug.LogWarning("[SpeakButton] Mikrofon icazəsi verilmədi.");
        });
    }

    // ═══════════════════════════════════════════════════════
    //  Pointer — Bas & Burax
    // ═══════════════════════════════════════════════════════

    public void OnPointerDown(PointerEventData _)
    {
        if (!_isEnabled) return;
        _pointerHeld = true;

        if (useFallbackMode)
        {
            OnTranscriptionReceived?.Invoke("__FALLBACK_OK__");
            return;
        }

        if (_sessionActive) return;

        _pendingResult = null;
        StartRecordingSession();
    }

    public void OnPointerUp(PointerEventData _)
    {
        _pointerHeld = false;

        if (useFallbackMode) return;
        if (!_isEnabled) return;

        StopPulse();

        if (_sessionActive)
        {
            // ForceStop: indiyə qədər yazılanı işlə → OnResultReceived atılacaq
            SpeechToText.ForceStop();
            _sessionActive = false;
        }

        // Düymə basılı ikən saxlanmış aralıq nəticəni indi çatdır
        if (_pendingResult != null)
        {
            string t = _pendingResult;
            _pendingResult = null;
            FireResult(t);
        }
    }

    // ═══════════════════════════════════════════════════════
    //  ISpeechToTextListener
    // ═══════════════════════════════════════════════════════

    void ISpeechToTextListener.OnReadyForSpeech()
    {
        Debug.Log("[SpeakButton] Mikrofon hazırdır.");
        StartPulse();
        OnRecordingStarted?.Invoke();
    }

    void ISpeechToTextListener.OnBeginningOfSpeech()
    {
        Debug.Log("[SpeakButton] Nitq başladı.");
    }

    void ISpeechToTextListener.OnVoiceLevelChanged(float level)
    {
        // Pulse sürətini voice level-ə görə dəyişmək istəsən bura yaz
    }

    void ISpeechToTextListener.OnPartialResultReceived(string spokenText)
    {
        if (!string.IsNullOrEmpty(spokenText))
            Debug.Log($"[SpeakButton] 🔄 Aralıq: \"{spokenText}\"");
    }

    void ISpeechToTextListener.OnResultReceived(string spokenText, int? errorCode)
    {
        _sessionActive = false;
        StopPulse();

        // 0 = Cancel() ilə ləğv edildi
        if (errorCode == 0)
        {
            Debug.Log("[SpeakButton] Sessiya ləğv edildi.");
            return;
        }

        // 6 = heç danışmadan timeout
        if (errorCode == 6)
        {
            Debug.Log("[SpeakButton] Sükut timeout.");
            OnRecordingError?.Invoke("Heç bir səs aşkarlanmadı.");
            return;
        }

        if (errorCode.HasValue)
        {
            Debug.LogWarning($"[SpeakButton] Xəta kodu: {errorCode}");
            OnRecordingError?.Invoke($"Xəta: {errorCode}");
            return;
        }

        if (string.IsNullOrWhiteSpace(spokenText))
        {
            OnRecordingError?.Invoke("Boş nəticə.");
            return;
        }

        // Düymə hələ basılıdırsa → nəticəni saxla, yenidən dinlə
        if (_pointerHeld && _isEnabled)
        {
            _pendingResult = spokenText;
            Debug.Log($"[SpeakButton] Düymə basılı — aralıq nəticə: \"{spokenText}\", davam edir...");
            StartRecordingSession();
            return;
        }

        // Düymə buraxılıbsa → birbaşa çatdır
        FireResult(spokenText);
    }

    // ═══════════════════════════════════════════════════════
    //  Yardımçı
    // ═══════════════════════════════════════════════════════

    private void StartRecordingSession()
    {
        if (!SpeechToText.IsServiceAvailable())
        {
            Debug.LogWarning("[SpeakButton] Servis hazır deyil.");
            OnRecordingError?.Invoke("Səs tanıma servisi hazır deyil.");
            return;
        }

        if (SpeechToText.IsBusy())
        {
            Debug.LogWarning("[SpeakButton] Servis məşğuldur.");
            return;
        }

        bool started = SpeechToText.Start(this);
        if (started)
        {
            _sessionActive = true;
            Debug.Log("[SpeakButton] Sessiya başladı.");
        }
        else
        {
            Debug.LogWarning("[SpeakButton] Sessiya başlamadı.");
            OnRecordingError?.Invoke("Sessiya başlamadı.");
        }
    }

    private void FireResult(string text)
    {
        Debug.Log($"[SpeakButton] ✅ Final nəticə: \"{text}\"");
        OnTranscriptionReceived?.Invoke(text);
    }

    public void SetEnabled(bool state)
    {
        _isEnabled = state;
        _button.interactable = state;

        if (!state)
        {
            StopPulse();
            if (_sessionActive)
            {
                SpeechToText.Cancel();
                _sessionActive = false;
            }
        }
    }

    private void StartPulse()
    {
        if (pulseImage == null) return;
        _pulseTween?.Kill();
        pulseImage.color = activeColor;
        _pulseTween = pulseImage.transform
            .DOScale(1.25f, 0.5f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    private void StopPulse()
    {
        if (pulseImage == null) return;
        _pulseTween?.Kill();
        pulseImage.transform.localScale = Vector3.one;
        pulseImage.color = defaultColor;
    }

    private void OnDestroy()
    {
        StopPulse();
        if (_sessionActive)
        {
            SpeechToText.Cancel();
            _sessionActive = false;
        }
    }
}
