using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.EventSystems;

public class IngredientJar : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI & Visuals")]
    public TextMeshProUGUI wordText;
    public Image jarImage;
    public Image liquidImage;

    [Header("Drop Settings")]
    public float dropRadius = 150f;

    private RectTransform rectTransform;
    private Vector3 startWorldPosition;
    private Transform originalParent;
    private int originalSiblingIndex;
    private bool isAbsorbed = false;
    private Color originalColor;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (jarImage != null) originalColor = jarImage.color;
    }

    public void Setup(string word)
    {
        wordText.text = word;
        transform.localScale = Vector3.zero;
        transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);
        Invoke("SaveStartPosition", 0.1f);
    }

    private void SaveStartPosition()
    {
        startWorldPosition = rectTransform.position;
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();
    }

    public void OnPointerDown(PointerEventData eventData) { if (isAbsorbed) return; }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        // DÜZƏLİŞ: 'true' qoyuruq ki, UI-da qəfil yoxa çıxıb uçmasın, olduğu yerdə qalsın
        transform.SetParent(BoilingCauldronManager.Instance.gameUI.transform, true);
        transform.SetAsLastSibling();

        transform.DOScale(Vector3.one * 1.1f, 0.2f);

        // DÜZƏLİŞ: Sərt titrəmək əvəzinə yumşaq dalğalanır
        if (liquidImage != null)
            liquidImage.rectTransform.DOLocalRotate(new Vector3(0, 0, 15f), 0.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        // Ekran koordinatını daha stabil hesablamaq üçün əsas Canvas-ı (gameUI) referans alırıq
        RectTransform canvasRect = BoilingCauldronManager.Instance.gameUI.GetComponent<RectTransform>();
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out Vector3 worldPoint))
        {
            rectTransform.position = worldPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        transform.DOScale(Vector3.one, 0.2f);

        // DÜZƏLİŞ: Sürüşdürməni buraxanda maye dərhal əvvəlki düz (0 dərəcə) formasına qayıdır
        if (liquidImage != null)
        {
            liquidImage.rectTransform.DOKill();
            liquidImage.rectTransform.DOLocalRotate(Vector3.zero, 0.2f);
        }

        float distanceToCauldron = Vector2.Distance(rectTransform.position, BoilingCauldronManager.Instance.cauldronDropZone.position);

        if (distanceToCauldron < dropRadius) { BoilingCauldronManager.Instance.TryAddWord(this); }
        else { ResetPosition(); }
    }

    public void FlashHint()
    {
        Color goldGlow = new Color(1f, 0.9f, 0.5f, 1f);
        if (jarImage != null)
            jarImage.DOColor(goldGlow, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => { jarImage.color = originalColor; });
    }

    // DÜZƏLİŞ: Yoxa çıxmaq əvəzinə qazana havadan atılır və süzülür
    public void AbsorbIntoCauldron(Vector3 dropPosition)
    {
        isAbsorbed = true;

        Sequence absorbSequence = DOTween.Sequence();

        // 1. Banka qövs cızaraq (jump) qazanın mərkəzinə atılır (0.5 saniyə)
        absorbSequence.Append(transform.DOJump(dropPosition, 30f, 1, 0.5f).SetEase(Ease.InQuad)); // Hündürlüyü 30f etdim ki, çox uçmasın
        absorbSequence.Join(transform.DOScale(Vector3.one * 0.6f, 0.5f));

        // 2. Qazana düşəndə içində həll olurmuş kimi yavaşca şəffaflaşır
        if (jarImage != null) absorbSequence.Join(jarImage.DOFade(0, 0.3f).SetDelay(0.3f));
        if (liquidImage != null) absorbSequence.Join(liquidImage.DOFade(0, 0.3f).SetDelay(0.3f));
        if (wordText != null) absorbSequence.Join(wordText.DOFade(0, 0.3f).SetDelay(0.3f));

        absorbSequence.OnComplete(() => {
            // DÜZƏLİŞ: Sıçrayış ancaq banka qazana düşüb animasiya bitəndə işə düşəcək
            if (CauldronUIEffects.Instance != null) { CauldronUIEffects.Instance.PlaySplash(dropPosition); }
            gameObject.SetActive(false);
        });
    }

    public void ResetPosition()
    {
        transform.DOMove(startWorldPosition, 0.4f).SetEase(Ease.OutBounce).OnComplete(() => {
            transform.SetParent(originalParent);
            transform.SetSiblingIndex(originalSiblingIndex);
        });
    }
}