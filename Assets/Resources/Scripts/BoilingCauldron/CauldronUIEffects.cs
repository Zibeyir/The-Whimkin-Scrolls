using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class CauldronUIEffects : MonoBehaviour
{
    public static CauldronUIEffects Instance;

    [Header("Splash Settings")]
    public GameObject splashPrefab;      // Sıçrayış üçün UI Prefab (Image)
    public int splashPoolSize = 10;
    public int splashesPerDrop = 4;     // Bir düşüşdə neçə dənə sıçrayış obyekti çıxsın

    [Header("Bubble Pooling Settings")]
    public GameObject bubblePrefab;
    public Transform bubbleContainer;
    public int bubblePoolSize = 20;
    public float minSpawnDelay = 0.5f;
    public float maxSpawnDelay = 1.5f;

    private Queue<GameObject> bubblePool = new Queue<GameObject>();
    private Queue<GameObject> splashPool = new Queue<GameObject>();

    private void Awake()
    {
        Instance = this;
        InitializePools();
    }

    private void Start()
    {
        if (bubblePrefab != null && bubbleContainer != null)
        {
            StartCoroutine(SpawnBubblesRoutine());
        }
    }

    private void InitializePools()
    {
        // Bubble Pool
        for (int i = 0; i < bubblePoolSize; i++)
        {
            GameObject obj = Instantiate(bubblePrefab, bubbleContainer);
            obj.SetActive(false);
            bubblePool.Enqueue(obj);
        }

        // Splash Pool
        for (int i = 0; i < splashPoolSize; i++)
        {
            GameObject obj = Instantiate(splashPrefab, bubbleContainer); // Splash-lar da eyni container-də ola bilər
            obj.SetActive(false);
            splashPool.Enqueue(obj);
        }
    }

    // --- SPLASH BURST (SUYA DÜŞMƏ EFFEKTİ) ---
    public void PlaySplash(Vector3 dropPosition, Color splashColor)
    {
        if (splashPrefab == null) return;

        // Bir neçə sıçrayış obyekti yaradaraq yayılma effekti veririk
        for (int i = 0; i < splashesPerDrop; i++)
        {
            GameObject splash = GetFromPool(splashPool, splashPrefab);
            Image splashImg = splash.GetComponent<Image>();
            RectTransform rect = splash.GetComponent<RectTransform>();

            // Pozisiya və random şəkil seçimi
            splash.transform.position = dropPosition;

            splashImg.color = new Color(splashColor.r, splashColor.g, splashColor.b, 1f);

            // Random ölçü və yayılma istiqaməti
            float randomScale = Random.Range(0.5f, 1.2f);
            rect.localScale = Vector3.zero;

            float targetX = Random.Range(-100f, 100f); // Yanlara yayılma
            float targetY = Random.Range(100f, 200f);  // Yuxarı sıçrama
            //rect.localScale = new Vector3(targetX>0?-1:1, 1, 1);
            // Animasiya: Yuxarı və yanlara sıçrayış, eyni zamanda fade out
            rect.DOScale(new Vector3(targetX > 0 ? -1 : 1, 1, 1) * randomScale, 0.2f);
            rect.DOAnchorPos(rect.anchoredPosition + new Vector2(targetX, targetY), 0.5f).SetEase(Ease.OutQuad);

            splashImg.DOFade(0, 0.5f).SetDelay(0.1f).OnComplete(() => {
                ReturnToPool(splashPool, splash);
            });
        }
    }

    // --- BUBBLE MƏNTİQİ ---
    private IEnumerator SpawnBubblesRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minSpawnDelay, maxSpawnDelay));
            SpawnSingleBubble();
        }
    }

    public void TriggerWrongBubbles()
    {
        StartCoroutine(WrongBubblesRoutine());
    }

    private IEnumerator WrongBubblesRoutine()
    {
        for (int i = 0; i < 15; i++)
        {
            SpawnSingleBubble();
            yield return new WaitForSeconds(0.06f);
        }
    }

    private void SpawnSingleBubble()
    {
        GameObject bubble = GetFromPool(bubblePool, bubblePrefab);
        Image bubbleImg = bubble.GetComponent<Image>();
        RectTransform rect = bubble.GetComponent<RectTransform>();

        float randomX = Random.Range(-150f, 150f);
        rect.anchoredPosition = new Vector2(randomX, -50f);
        float randomScale = Random.Range(0.4f, 1.2f);
        rect.localScale = new Vector3(randomScale, randomScale, 1f);
        bubbleImg.color = Color.white;

        rect.DOAnchorPosY(250f, Random.Range(1.5f, 2.5f)).SetEase(Ease.OutQuad);
        rect.DOAnchorPosX(randomX + Random.Range(-40f, 40f), 2f).SetEase(Ease.InOutSine);

        bubbleImg.DOFade(0, 2f).SetEase(Ease.InExpo).OnComplete(() => {
            ReturnToPool(bubblePool, bubble);
        });
    }

    // --- GENERİK POOL FUNKSİYALARI ---
    private GameObject GetFromPool(Queue<GameObject> pool, GameObject prefab)
    {
        if (pool.Count > 0)
        {
            GameObject obj = pool.Dequeue();
            obj.SetActive(true);
            return obj;
        }
        return Instantiate(prefab, bubbleContainer);
    }

    private void ReturnToPool(Queue<GameObject> pool, GameObject obj)
    {
        obj.SetActive(false);
        pool.Enqueue(obj);
    }
}