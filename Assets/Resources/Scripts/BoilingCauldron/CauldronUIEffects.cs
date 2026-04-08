using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class CauldronUIEffects : MonoBehaviour
{
    public static CauldronUIEffects Instance;

    [Header("Splash Effect")]
    public Image splashImage;

    [Header("Bubbles")]
    public GameObject bubblePrefab;
    public Transform bubbleContainer;
    public float minSpawnDelay = 0.5f;
    public float maxSpawnDelay = 1.5f;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (splashImage != null) splashImage.gameObject.SetActive(false);
        if (bubblePrefab != null && bubbleContainer != null)
        {
            StartCoroutine(SpawnBubblesRoutine());
        }
    }

    public void PlaySplash(Vector3 dropPosition)
    {
        if (splashImage == null) return;

        splashImage.gameObject.SetActive(true);
        splashImage.transform.position = dropPosition;
        splashImage.transform.localScale = Vector3.zero;
        splashImage.color = new Color(splashImage.color.r, splashImage.color.g, splashImage.color.b, 1f);

        // DÜZƏLİŞ: 2 saniyə əvəzinə 0.4 saniyəyə sıçrayıb yox olur
        splashImage.transform.DOScale(Vector3.one * 1.5f, 0.4f).SetEase(Ease.OutQuad);
        splashImage.DOFade(0, 0.4f).OnComplete(() => {
            splashImage.gameObject.SetActive(false);
        });
    }

    private IEnumerator SpawnBubblesRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minSpawnDelay, maxSpawnDelay));
            SpawnSingleBubble();
        }
    }

    // YENİ: Səhv cavab verəndə qazandan birdən-birə çoxlu bubble çıxıb daşsın
    public void TriggerWrongBubbles()
    {
        if (bubblePrefab == null || bubbleContainer == null) return;

        for (int i = 0; i < 15; i++) // 15 qabarcıq birdən çıxır
        {
            SpawnSingleBubble();
        }
    }

    private void SpawnSingleBubble()
    {
        GameObject bubble = Instantiate(bubblePrefab, bubbleContainer);
        Image bubbleImg = bubble.GetComponent<Image>();
        RectTransform rect = bubble.GetComponent<RectTransform>();

        float randomX = Random.Range(-100f, 100f);
        rect.anchoredPosition = new Vector2(randomX, -50f);

        // YENİ: Qabarcıqların ölçüsü tamamilə random olacaq (böyük-kiçik)
        float randomScale = Random.Range(0.4f, 1.2f);
        rect.localScale = new Vector3(randomScale, randomScale, 1f);

        rect.DOAnchorPosY(200f, Random.Range(1.5f, 2.5f)).SetEase(Ease.OutQuad);
        rect.DOAnchorPosX(randomX + Random.Range(-40f, 40f), 2f).SetEase(Ease.InOutSine);

        bubbleImg.DOFade(0, 2f).SetEase(Ease.InExpo).OnComplete(() => {
            Destroy(bubble);
        });
    }
}