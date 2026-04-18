using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// ─────────────────────────────────────────────────────────────
//  ImageOptionUI.cs
//  Hər üç şəkil seçimi buttonunun davranışı.
//  CallingHornManager tərəfindən Setup() ilə idarə edilir.
// ─────────────────────────────────────────────────────────────

[RequireComponent(typeof(Button))]
public class ImageOptionUI : MonoBehaviour
{
    [Header("Bağlantılar")]
    public Image displayImage;
    public Image correctOverlay;          // Yaşıl ✓ overlay (initially hidden)
    public Image wrongOverlay;            // Qırmızı ✗ overlay (initially hidden)

    // ── Public Property — CallingHornManager-ın hansının doğru olduğunu bilməsi üçün
    public bool IsCorrect { get; private set; }

    private Button _button;
    // Callback: bu option-un referansını + isCorrect-i qaytarır
    private System.Action<ImageOptionUI, bool> _onSelected;
    private Vector3 _originalScale;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _originalScale = transform.localScale;

        if (correctOverlay != null) correctOverlay.gameObject.SetActive(false);
        if (wrongOverlay   != null) wrongOverlay.gameObject.SetActive(false);
    }

    // ── CallingHornManager çağırır ──────────────────────────
    public void Setup(Sprite sprite, bool isCorrect,
                      System.Action<ImageOptionUI, bool> onSelected)
    {
        IsCorrect    = isCorrect;
        _onSelected  = onSelected;
        displayImage.sprite = sprite;

        ResetVisuals();
        _button.interactable = true;
        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        _button.interactable = false;       // çift basışı önlə
        _onSelected?.Invoke(this, IsCorrect);
    }

    // ── Vizual Geri Bildirim ────────────────────────────────

    public void ShowCorrect()
    {
        if (correctOverlay != null) correctOverlay.gameObject.SetActive(true);
        transform.DOKill();
        transform.DOPunchScale(Vector3.one * 0.18f, 0.45f, 5, 0.5f);
    }

    public void ShowWrong()
    {
        if (wrongOverlay != null) wrongOverlay.gameObject.SetActive(true);
        transform.DOKill();
        transform.DOShakePosition(0.35f, 9f, 18, 90f, false, true);
    }

    // Yanlış basıldığında düzgün cavabı işıqlandır
    public void HighlightAsAnswer()
    {
        if (correctOverlay != null) correctOverlay.gameObject.SetActive(true);
        transform.DOKill();
        transform.DOScale(_originalScale * 1.12f, 0.25f).SetEase(Ease.OutBack);
    }

    public void SetInteractable(bool state)
    {
        _button.interactable = state;
    }

    public void ResetVisuals()
    {
        transform.DOKill();
        transform.localScale = _originalScale;

        if (correctOverlay != null) correctOverlay.gameObject.SetActive(false);
        if (wrongOverlay   != null) wrongOverlay.gameObject.SetActive(false);
    }
}
