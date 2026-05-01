using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// ─────────────────────────────────────────────────────────────
//  HollowOakLeaf.cs
//  Hər yarpaq GameObject-inə qoşulur.
//  HollowOakManager tərəfindən idarə edilir.
// ─────────────────────────────────────────────────────────────

[RequireComponent(typeof(Button))]
public class HollowOakLeaf : MonoBehaviour
{
    [HideInInspector] public string colorId;   // "yellow", "blue" ...

    private Button   _btn;
    private Image    _img;
    private Vector3  _originalScale;
    private Vector3  _originalPos;
    private Tween    _glowTween;

    // Callback → Manager
    public System.Action<HollowOakLeaf> OnLeafTapped;

    // ─── Setup ────────────────────────────────────────────────
    private void Awake()
    {
        _btn          = GetComponent<Button>();
        _img          = GetComponent<Image>();
        _originalScale = transform.localScale;
        _originalPos   = transform.localPosition;

        _btn.onClick.AddListener(() => OnLeafTapped?.Invoke(this));
    }

    // Yarpağı aktiv/deaktiv et (əvvəlcə bəzi yarpaqlar gizlidir)
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    // Player input zamanı tap/untap
    public void SetInteractable(bool state)
    {
        _btn.interactable = state;
    }

    // ─── Animasiyalar ─────────────────────────────────────────

    // Düzgün basıldıqda: işıq + bounce
    public void PlayCorrectAnim()
    {
        _glowTween?.Kill();
        transform.DOKill();

        // Bounce
        transform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 5, 0.5f);

        // Glow: brightness artır, sonra geri gəlir
        _img.DOColor(Color.white, 0.15f).OnComplete(() =>
            _img.DOColor(GetOriginalColor(), 0.25f));
    }

    // Yanlış basıldıqda: sallama
    public void PlayWrongAnim()
    {
        transform.DOKill();
        transform.DOShakePosition(0.3f, 10f, 20, 90f, false, true);
    }

    // Raund başında yuxarıdan düşür (yeni yarpaqlara)
    public void PlayFallAnimation(float delay = 0f)
    {
        Vector3 startPos = _originalPos + new Vector3(0f, 600f, 0f);
        transform.localPosition = startPos;
        gameObject.SetActive(true);

        transform.DOLocalMove(_originalPos, 0.7f)
            .SetEase(Ease.OutBounce)
            .SetDelay(delay);
    }

    // Zərif görünüş effekti (projection zamanı hint üçün)
    public void StartHintGlow()
    {
        _glowTween?.Kill();
        _glowTween = _img.DOColor(Color.white, 0.4f)
            .SetLoops(6, LoopType.Yoyo)
            .OnComplete(() => _img.DOColor(GetOriginalColor(), 0.2f));
    }

    public void StopGlow()
    {
        _glowTween?.Kill();
        _img.color = GetOriginalColor();
    }

    // ─── Yardımçı ─────────────────────────────────────────────
    private Color GetOriginalColor() => _img.color;

    private void OnDestroy()
    {
        _glowTween?.Kill();
        transform.DOKill();
    }
}
