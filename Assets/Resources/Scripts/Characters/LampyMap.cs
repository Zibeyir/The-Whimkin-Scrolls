using UnityEngine;
using System.Collections.Generic;

public class LampyMap : MonoBehaviour
{
    public static LampyMap Instance; // Başqa skriptlərdən rahat çağırmaq üçün

    [Header("Hərəkət Ayarları")]
    public float flySpeed = 150f;      // Uçuş sürəti
    public float hoverSpeed = 2f;      // Hədəfə çatanda yuxarı-aşağı yellənmə sürəti
    public float hoverAmount = 10f;    // Yellənmə miqdarı (piksellə)

    [Header("Referanslar")]
    public ParticleSystem particles;
    public AudioSource audioSource;

    [Header("Hədəf Nöqtələri (Positions)")]
    // Inspector-da hədəf nöqtələrini (GameObject və ya UI elementləri) bura sürüşdür
    public List<RectTransform> targetPoints = new List<RectTransform>();

    private RectTransform rectTransform;
    private int currentTargetIndex = -1;
    private bool isFlyingToTarget = false;
    private Vector2 hoverBasePosition;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        rectTransform = GetComponent<RectTransform>();
    }

    private void Start()
    {
        // Başlanğıcda əgər listdə nöqtə varsa, 0-cı nöqtəyə (Məsələn, Mika-nın yanı) getsin
        if (targetPoints.Count > 0)
        {
            FlyToPoint(0);
        }
    }

    private void Update()
    {
        if (currentTargetIndex < 0 || currentTargetIndex >= targetPoints.Count) return;

        RectTransform target = targetPoints[currentTargetIndex];

        if (isFlyingToTarget)
        {
            // Hədəfə doğru hərəkət
            rectTransform.anchoredPosition = Vector2.MoveTowards(
                rectTransform.anchoredPosition,
                target.anchoredPosition,
                flySpeed * Time.deltaTime
            );

            // İstiqamətə görə üzünü çevirmək (Sağa və ya Sola)
            float directionX = target.anchoredPosition.x - rectTransform.anchoredPosition.x;
            if (Mathf.Abs(directionX) > 0.1f)
            {
                rectTransform.localScale = new Vector3(-Mathf.Sign(directionX), 1f, 1f);
            }

            // Hədəfə çatdıqdan sonra Hover rejiminə keç
            if (Vector2.Distance(rectTransform.anchoredPosition, target.anchoredPosition) < 1f)
            {
                isFlyingToTarget = false;
                hoverBasePosition = target.anchoredPosition; // Yellənmənin mərkəz nöqtəsini yadda saxla
            }
        }
        else
        {
            // Hədəfdədir, yüngülcə yuxarı-aşağı yellənir (Hover effect)
            float newY = hoverBasePosition.y + Mathf.Sin(Time.time * hoverSpeed) * hoverAmount;
            rectTransform.anchoredPosition = new Vector2(hoverBasePosition.x, newY);
        }
    }

    // Başqa skriptlərdən (məsələn MapManager) bu funksiyanı çağıra bilərsən
    // LampyStart.Instance.FlyToPoint(1); // 1 nömrəli hədəfə uçur
    public void FlyToPoint(int index)
    {
        if (index >= 0 && index < targetPoints.Count)
        {
            currentTargetIndex = index;
            isFlyingToTarget = true; // Uçuş rejimini aktivləşdirir
        }
        else
        {
            Debug.LogWarning("Lampy: Göstərilən index siyahıda yoxdur!");
        }
    }

    public void OnClick()
    {
        if (particles != null)
            particles.Play();

        if (audioSource != null)
            audioSource.Play();
    }
}