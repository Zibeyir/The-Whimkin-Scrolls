using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

// ─────────────────────────────────────────────────────────────
//  HollowOakLeaf.cs  (v2 — Organik Düşmə Animasiyası)
//  Hər yarpaq GameObject-inə qoşulur.
//  HollowOakManager tərəfindən idarə edilir.
// ─────────────────────────────────────────────────────────────

[RequireComponent(typeof(Button))]
public class HollowOakLeaf : MonoBehaviour
{
    [HideInInspector] public string colorId;

    private Button _btn;
    private Image _img;
    private Vector3 _originalScale;
    private Vector3 _originalLocalPos;
    private Color _originalColor;
    private Tween _glowTween;
    private Coroutine _fallCoroutine;

    public System.Action<HollowOakLeaf> OnLeafTapped;

    // ─── Awake ────────────────────────────────────────────────
    private void Awake()
    {
        _btn = GetComponent<Button>();
        _img = GetComponent<Image>();
        _originalScale = transform.localScale;
        _originalLocalPos = transform.localPosition;
        _originalColor = _img.color;

        _btn.onClick.AddListener(() => OnLeafTapped?.Invoke(this));
    }

    // ─── Public API ───────────────────────────────────────────

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    public void SetInteractable(bool state)
    {
        _btn.interactable = state;
    }

    // ─── Organik Düşmə Animasiyası ────────────────────────────
    // Yarpaq yuxarı kənardakı təsadüfi nöqtədən başlayıb
    // əyri yolla (S-şəkil) hədəf pozisiyasına düşür.
    // Döngüdə hafif yellənmə + dönmə effekti verilir.

    public void PlayFallAnimation(float delay = 0f)
    {
        if (_fallCoroutine != null) StopCoroutine(_fallCoroutine);

        // ⚡ BUG FIX: inactive GameObject-də StartCoroutine işləmir.
        // Əvvəl aktiv et + alpha=0 ilə gizlət, sonra coroutine başlat.
        gameObject.SetActive(true);
        _img.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, 0f);

        _fallCoroutine = StartCoroutine(FallRoutine(delay));
    }

    private IEnumerator FallRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);

        // (gameObject artıq aktivdir — PlayFallAnimation-da edildi)
        transform.localScale = _originalScale * 0.6f;

        // Ekranın üst kısmından başla, hedef pozisiyaya göre x rastgele kaydır
        Vector3 target = _originalLocalPos;
        float startX = target.x + Random.Range(-80f, 80f);
        float startY = target.y + Random.Range(700f, 950f);  // Ekranın üstü
        transform.localPosition = new Vector3(startX, startY, target.z);

        // Rotasiya başlangıcı
        float startRot = Random.Range(-25f, 25f);
        float endRot = Random.Range(-15f, 15f);
        transform.localRotation = Quaternion.Euler(0f, 0f, startRot);

        float duration = Random.Range(1.0f, 1.5f);

        // Fade in
        _img.DOFade(1f, 0.3f);

        // Ölçü böyüyür
        transform.DOScale(_originalScale, duration * 0.7f).SetEase(Ease.OutBack);

        // Dönmə — havada yellənmə hissi
        transform.DOLocalRotate(new Vector3(0f, 0f, endRot), duration)
            .SetEase(Ease.InOutSine);

        // Yerə enmə: əyri yol (iki ara nöqtə ilə)
        // Yarpaq S-şəkil çizir: sola, sonra sağa
        float sway1X = startX + Random.Range(-60f, 60f);
        float sway1Y = startY - (startY - target.y) * 0.4f;
        float sway2X = target.x + Random.Range(-40f, 40f);
        float sway2Y = startY - (startY - target.y) * 0.75f;

        Vector3[] path = new Vector3[]
        {
            new Vector3(sway1X, sway1Y, target.z),
            new Vector3(sway2X, sway2Y, target.z),
            target
        };

        yield return transform.DOLocalPath(path, duration, PathType.CatmullRom)
            .SetEase(Ease.InQuad)
            .WaitForCompletion();

        // Yumuşaq iniş: balaca bounce
        transform.DOLocalMoveY(target.y - 8f, 0.08f).SetEase(Ease.OutQuad)
            .OnComplete(() =>
                transform.DOLocalMoveY(target.y, 0.12f).SetEase(Ease.InQuad));

        // Rotasiyanı sıfırla
        transform.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.OutSine);

        // Ölçüyü sıfırla
        transform.DOScale(_originalScale, 0.15f);

        _fallCoroutine = null;
    }

    // ─── Oyun Animasiyaları ───────────────────────────────────

    // Düzgün basıldıqda: parlaq bounce + fairy glow
    public void PlayCorrectAnim()
    {
        _glowTween?.Kill();
        transform.DOKill();

        transform.DOPunchScale(Vector3.one * 0.3f, 0.4f, 5, 0.5f);

        // Brief white flash → original
        Color flash = Color.white;
        flash.a = _originalColor.a;
        _img.DOColor(flash, 0.1f)
            .OnComplete(() => _img.DOColor(_originalColor, 0.2f));
    }

    // Yanlış basıldıqda
    public void PlayWrongAnim()
    {
        transform.DOKill();
        transform.DOShakePosition(0.35f, 10f, 20, 90f, false, true);
        _img.DOColor(new Color(1f, 0.3f, 0.3f, _originalColor.a), 0.1f)
            .OnComplete(() => _img.DOColor(_originalColor, 0.3f));
    }

    // Lampy Hint — yarpaq titrəyir (3 dəfə yüngül sallama)
    public void StartHintGlow()
    {
        _glowTween?.Kill();
        transform.DOKill();

        // Yüngül, davamlı titrəmə — yanlış animasiyasından daha zəif
        transform.DOShakePosition(1.8f, strength: 4f, vibrato: 12, randomness: 60f,
                                  snapping: false, fadeOut: true);

        // Eyni zamanda hafif ölçü titrəməsi
        _glowTween = transform.DOPunchScale(Vector3.one * 0.08f, 1.8f, 6, 0.4f);
    }

    public void StopGlow()
    {
        _glowTween?.Kill();
        _img.color = _originalColor;
    }

    private void OnDestroy()
    {
        _glowTween?.Kill();
        transform.DOKill();
        if (_fallCoroutine != null) StopCoroutine(_fallCoroutine);
    }
}