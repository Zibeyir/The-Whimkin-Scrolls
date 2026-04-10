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
    public Image glowImage;
    [Header("Drop Settings")]
    public float dropRadius = 150f;

    private RectTransform rectTransform;
    private Vector3 startWorldPosition;
    private Transform originalParent;
    private int originalSiblingIndex;
    private bool isAbsorbed = false;
    private Color originalColor;

    // Bankanın öz qrammatik rəngi
    public Color myColor;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (jarImage != null) originalColor = jarImage.color;
    }

    // YENİ: Rəng qəbul edir və tətbiq edir
    public void Setup(string word, Color color)
    {
        wordText.text = word;
        myColor = color; // Rəngi yadda saxlayır

        // İçindəki mayeni qrammatik rəngə boyayır
        if (liquidImage != null) liquidImage.color = myColor;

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

        transform.SetParent(BoilingCauldronManager.Instance.gameUI.transform, true);
        transform.SetAsLastSibling();
        transform.DOScale(Vector3.one * 1.1f, 0.2f);

        if (liquidImage != null)
            liquidImage.rectTransform.DOLocalRotate(new Vector3(0, 0, 15f), 0.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;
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
        // Əvvəlcə şəklin tam şəffaf (alpha = 0) olduğundan əmin oluruq
        glowImage.color = new Color(glowImage.color.r, glowImage.color.g, glowImage.color.b, 0f);
        glowImage.gameObject.SetActive(true);

        // Sequence yaradırıq
        Sequence glowSeq = DOTween.Sequence();
        glowSeq.Append(glowImage.DOFade(1f, 0.3f)); // 0.3 saniyəyə tam görünür olur (Fade In)
        glowSeq.AppendInterval(0.4f);               // Ortada 0.2 saniyə tam parlaq qalır
        glowSeq.Append(glowImage.DOFade(0f, 0.3f)); // 0.3 saniyəyə yenidən yox olur (Fade Out)
        glowSeq.OnComplete(() => glowImage.gameObject.SetActive(false)); // Bitəndə obyekti söndürür
        //Color goldGlow = new Color(1f, 0.9f, 0.5f, 1f);
        //glowImage.DOFade(0, 0.3f).SetDelay(0.3f)
        //if (jarImage != null)
        //    jarImage.DOColor(goldGlow, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => { jarImage.color = originalColor; });
    }

    public void AbsorbIntoCauldron(Vector3 dropPosition)
    {
        isAbsorbed = true;
        float fadeTime = 0.3f; // Yox olma (fade) müddəti
        Sequence absorbSequence = DOTween.Sequence();

        // 1. Banka qazana tullanır (0.5 saniyə)
        absorbSequence.Append(transform.DOJump(dropPosition, 3f, 1, 0.5f).SetEase(Ease.InQuad));
        absorbSequence.Join(transform.DOScale(Vector3.one * 0.6f, 0.5f));

        // 2. Banka qazana çatanda (jump bitəndə) dərhal sıçrayışı (Splash) çağırırıq
        absorbSequence.AppendCallback(() => {
            if (CauldronUIEffects.Instance != null)
            {
                CauldronUIEffects.Instance.PlaySplash(dropPosition, myColor);
                BoilingCauldronManager.Instance.GetWaterColor(myColor); // Rəngi qazana əlavə edir
            }
        });

        // 3. Sıçrayışdan dərhal sonra (AppendInterval ilə cüzi gözləmə qoyula bilər) yox olma başlayır
        absorbSequence.AppendInterval(0.1f);

        if (jarImage != null) absorbSequence.Join(jarImage.DOFade(0, fadeTime));
        if (liquidImage != null) absorbSequence.Join(liquidImage.DOFade(0, fadeTime));
        if (wordText != null) absorbSequence.Join(wordText.DOFade(0, fadeTime));

        absorbSequence.OnComplete(() => {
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