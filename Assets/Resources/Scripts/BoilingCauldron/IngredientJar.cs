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

        // UI-ın yerini tam alması üçün bir az gözləyirik
        Invoke("SaveStartPosition", 0.1f);
    }

    private void SaveStartPosition()
    {
        startWorldPosition = rectTransform.position;
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();
    }

    // --- YENİLƏNMİŞ SÜRÜŞDÜRMƏ MƏNTİQİ ---

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isAbsorbed) return;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        // Obyekti Layout Group-dan qoparıb ən üst UI panelinə atırıq ki, rahat hərəkət etsin
        transform.SetParent(BoilingCauldronManager.Instance.gameUI.transform);
        transform.SetAsLastSibling();

        transform.DOScale(Vector3.one * 1.1f, 0.2f);

        if (liquidImage != null)
            liquidImage.rectTransform.DOLocalRotate(new Vector3(0, 0, 10f), 0.2f).SetLoops(-1, LoopType.Yoyo);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        // UI-da barmağın dəqiq yerini tapmaq üçün ən düzgün Unity metodu
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out Vector3 worldPoint))
        {
            rectTransform.position = worldPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isAbsorbed) return;

        transform.DOScale(Vector3.one, 0.2f);
        if (liquidImage != null) liquidImage.rectTransform.DOKill();

        float distanceToCauldron = Vector2.Distance(rectTransform.position, BoilingCauldronManager.Instance.cauldronDropZone.position);

        if (distanceToCauldron < dropRadius)
        {
            BoilingCauldronManager.Instance.TryAddWord(this);
        }
        else
        {
            ResetPosition();
        }
    }

    public void FlashHint()
    {
        Color goldGlow = new Color(1f, 0.9f, 0.5f, 1f);
        if (jarImage != null)
        {
            jarImage.DOColor(goldGlow, 0.4f).SetLoops(4, LoopType.Yoyo).OnComplete(() => { jarImage.color = originalColor; });
        }
    }

    public void AbsorbIntoCauldron(Vector3 dropPosition)
    {
        isAbsorbed = true;
        transform.DOMove(dropPosition, 0.3f).SetEase(Ease.InBack);
        transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() => { gameObject.SetActive(false); });
    }

    public void ResetPosition()
    {
        // Geri qayıdanda təzədən köhnə Layout-un içinə salırıq
        transform.DOMove(startWorldPosition, 0.4f).SetEase(Ease.OutBounce).OnComplete(() => {
            transform.SetParent(originalParent);
            transform.SetSiblingIndex(originalSiblingIndex);
        });
    }
}