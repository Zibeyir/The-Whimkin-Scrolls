using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using Meta.WitAi;
using Meta.WitAi.Json;

// ─────────────────────────────────────────────────────────────
//  SpeakButtonHandler.cs
//  "Speak" düyməsini basıb-saxla → Meta Voice SDK ilə səs yaz.
//  Transkripsiya alındıqdan sonra OnTranscriptionReceived event-i atır.
//
//  Inspector-da:
//    • witService   → Wit komponenti (VoiceService)
//    • speakButton  → Button komponenti
//    • pulseImage   → Glow / dalğa animasiya üçün Image (isteğe bağlı)
// ─────────────────────────────────────────────────────────────

[RequireComponent(typeof(Button))]
public class SpeakButtonHandler : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("Meta Voice SDK")]
    [SerializeField] private Wit witService;   // Inspector-dan sürüklə

    [Header("UI")]
    [SerializeField] private Image  pulseImage;          // Glow effekti
    [SerializeField] private Color  activeColor  = new Color(0.3f, 1f, 0.4f, 1f);
    [SerializeField] private Color  defaultColor = Color.white;

    // ── Events ────────────────────────────────────────────────
    // CallingHornManager abunə olur
    public System.Action<string> OnTranscriptionReceived;
    public System.Action         OnRecordingStarted;
    public System.Action         OnRecordingStopped;
    public System.Action<string> OnRecordingError;

    // ── State ─────────────────────────────────────────────────
    private bool _isRecording = false;
    private bool _isEnabled = true;
    private bool _pointerHeld = false;   // ← YENİ
    private Button _button;
    private Tween _pulseTween;

    // ── Fallback (mikrofonsuz cihazlar üçün) ─────────────────
    [Header("Fallback (Mikrofonsuz cihaz)")]
    [Tooltip("True olduqda Meta Voice istifadə etmər, tap-to-confirm rejimi açılar.")]
    public bool useFallbackMode = false;

    // ── Unity Lifecycle ───────────────────────────────────────
    private void Awake()
    {
        _button = GetComponent<Button>();

        // Cihazda mikrofon yoxdursa fallback rejimi avtomatik açılır
        useFallbackMode = Microphone.devices.Length == 0;

        if (useFallbackMode)
            Debug.Log("[SpeakButton] Mikrofon tapılmadı — fallback rejimi aktiv.");
        else
            Debug.Log($"[SpeakButton] Mikrofon tapıldı: {Microphone.devices[0]}");
    }

    private void OnEnable()
    {
        if (witService == null) return;

        witService.VoiceEvents.OnFullTranscription.AddListener(HandleFullTranscription);
        witService.VoiceEvents.OnError.AddListener(HandleError);
        witService.VoiceEvents.OnStoppedListening.AddListener(HandleStoppedListening);
    }

    private void OnDisable()
    {
        if (witService == null) return;

        witService.VoiceEvents.OnFullTranscription.RemoveListener(HandleFullTranscription);
        witService.VoiceEvents.OnError.RemoveListener(HandleError);
        witService.VoiceEvents.OnStoppedListening.RemoveListener(HandleStoppedListening);
    }

    // ── Pointer Events (Bas-saxla məntiqi) ───────────────────
    public void OnPointerDown(PointerEventData _)
    {
        if (!_isEnabled) return;
        _pointerHeld = true;   // ← ƏLAVƏ ET (ilk sətir kimi)

        if (useFallbackMode)
        {
            OnTranscriptionReceived?.Invoke("__FALLBACK_OK__");
            return;
        }

        if (_isRecording) return;
        _isRecording = true;

        StartPulse();
        OnRecordingStarted?.Invoke();
        witService.Activate();
    }

    public void OnPointerUp(PointerEventData _)
    {
        _pointerHeld = false;   // ← ƏLAVƏ ET (ilk sətir kimi)

        if (!_isEnabled || useFallbackMode) return;
        if (!_isRecording) return;
        witService.Deactivate();
        StopPulse();
    }

    // ── Meta Voice SDK Callback-ları ──────────────────────────
    private void HandleFullTranscription(string transcription)
    {
        _isRecording = false;
        StopPulse();
        OnRecordingStarted = null;  // guard

        if (string.IsNullOrWhiteSpace(transcription))
        {
            OnRecordingError?.Invoke("Boş transkripsiya alındı.");
            return;
        }

        OnTranscriptionReceived?.Invoke(transcription);
    }

    private void HandleError(string code, string message)
    {
        _isRecording = false;
        StopPulse();
        Debug.LogWarning($"[SpeakButton] Meta Wit xətası: {code} – {message}");
        OnRecordingError?.Invoke(message);
    }

    private void HandleStoppedListening()
    {
        // Düymə hələ basılıdırsa → Wit yenidən başlasın, UI-a toxunma
        if (_pointerHeld && _isEnabled)
        {
            witService.Activate();   // dərhal yenidən dinlə
            return;
        }

        if (_isRecording)
        {
            _isRecording = false;
            StopPulse();
        }
    }

    // ── Public API ────────────────────────────────────────────
    public void SetEnabled(bool state)
    {
        _isEnabled = state;
        _button.interactable = state;
        if (!state) StopPulse();
    }

    // ── Dalğa / Pulse Animasiya ───────────────────────────────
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
}
