using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening; // Animasiyalar üçün

public class ProfileManager : MonoBehaviour
{
    [Header("UI Elementləri")]
    public TextMeshProUGUI playerNameText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI levelTextMap;

    public TextMeshProUGUI tokensText;
    public Slider xpProgressBar; // GDD: Wooden frame progress bar [cite: 169, 170]
    public Image playerPortrait;
    public Button closeButton;   // ❌ Qırmızı çıxış düyməsi [cite: 177]

    [Header("Avatar Şəkilləri")]
    [Tooltip("Oyunçunun seçə biləcəyi bütün xarakter şəkillərini sırayla bura yığ (ID 0, 1, 2...)")]
    public Sprite[] characterSprites;
    public GameObject[] Fragments;
    private void OnEnable()
    {
        // Panel hər dəfə açılanda məlumatları yeniləsin
        //UpdateProfileUI();
    }

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseProfile);
        }
        UpdateProfileUI();
    }

    public void UpdateProfileUI()
    {
        // 1. Tək Həqiqət Mənbəyindən (SaveSystem) məlumatları oxuyuruq
        PlayerData data = SaveSystem.Load();

        // 2. Ad və Token sayını ekrana yazırıq
        if (playerNameText != null) playerNameText.text = data.playerName;
        if (tokensText != null) tokensText.text = data.tokens.ToString();

        // 3. GDD Riyaziyyatı: Hər 5 token = 1 Level. Qalan tokenlər = XP (Hərəsi 20 XP) [cite: 184, 201]
        int calculatedLevel = (data.tokens / 5) + 1;
        int calculatedXP = (data.tokens % 5) * 20;

        // (İstəyə bağlı) Əgər level fərqlidirsə, yaddaşı da yeniləyə bilərik
        if (data.level != calculatedLevel || data.xp != calculatedXP)
        {
            data.level = calculatedLevel;
            data.xp = calculatedXP;
            SaveSystem.Save(data);
        }
        if (data.scrollFragments.Count >= 1)
        {
            for (int i = 0; i < data.scrollFragments.Count; i++)
            {
                Fragments[i].SetActive(true);   
            }
        }
        if (levelText != null) levelText.text = calculatedLevel.ToString();
        levelTextMap.text = calculatedLevel.ToString();
        // 4. XP Bar animasiyası (DOTween ilə yumşaq dolma effekti) 
        if (xpProgressBar != null)
        {
            xpProgressBar.minValue = 0;
            xpProgressBar.maxValue = 100; // XP həmişə 100-də dolur

            // Paneli açanda bar sıfırdan başlasın və yavaş-yavaş indiki XP-yə dolsun
            xpProgressBar.value = 0;
            xpProgressBar.DOValue(calculatedXP, 1.5f).SetEase(Ease.OutCubic);
        }

        // 5. Xarakterin şəkli (ID-yə görə siyahıdan tapıb qoyuruq)
        if (playerPortrait != null && characterSprites.Length > 0)
        {
            // ID xətalarının qarşısını almaq üçün yoxlama
            if (data.characterID >= 0 && data.characterID < characterSprites.Length)
            {
                playerPortrait.sprite = characterSprites[data.characterID];
            }
        }
    }

    private void CloseProfile()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(SoundType.Click);
        }

        // GDD: Close button returns to Map [cite: 196] (Əgər panel kimi açılıbsa, sadəcə söndürürük)
        gameObject.SetActive(false);
    }
}