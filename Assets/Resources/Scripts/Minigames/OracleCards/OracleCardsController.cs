using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

public class OracleCardsController : MonoBehaviour
{
    [Header("Token Sequence UI")]
    public CanvasGroup blurOverlay; // Fonu qaraltmaq üçün
    public GameObject tokenSign;    // "You got a token" yazısı
    public RectTransform tokenImg;  // Token şəkli (animasiya üçün)
    public Button tokenButton;      // Tokenə toxunmaq üçün

    [Header("Audio")]
    public AudioSource sfxSource;
    public AudioClip correctSFX, incorrectSFX, tokenGotSFX, tokenTouchSFX;

    private PlayerData data;

    void Start()
    {
        data = SaveSystem.Load();
        tokenButton.onClick.AddListener(CollectToken);
    }

    // Mika-nın cavab reaksiyaları
    public void PlayReaction(bool isCorrect)
    {
        sfxSource.PlayOneShot(isCorrect ? correctSFX : incorrectSFX);
        // Round 1-2 məntiqini bura əlavə et (Gemstone və s.)
    }

    // Bütün turlardan sonra Token qazanma anı
    public void StartTokenSequence()
    {
        StartCoroutine(TokenRoutine());
    }

    IEnumerator TokenRoutine()
    {
        // 1. Blur və Qaraltma
        blurOverlay.gameObject.SetActive(true);
        blurOverlay.DOFade(1, 0.8f);
        yield return new WaitForSeconds(0.8f);

        // 2. İşarəni göstər və "You got a token" səsini ver
        tokenSign.SetActive(true);
        sfxSource.PlayOneShot(tokenGotSFX);

        // 3. Token Pulse Animasiyası (Gentle Glow)
        tokenImg.DOScale(1.15f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
    }

    void CollectToken()
    {
        sfxSource.PlayOneShot(tokenTouchSFX);
        tokenImg.DOKill(); // Animasiyanı dayandır

        // Tokeni profilə uçurmaq animasiyası (opsional)
        tokenImg.DOMove(new Vector3(900, 500, 0), 0.5f).OnComplete(() => {
            data.tokens++;
            SaveSystem.Save(data);
            tokenSign.SetActive(false);
            blurOverlay.DOFade(0, 0.3f).OnComplete(() => blurOverlay.gameObject.SetActive(false));
        });
    }
}