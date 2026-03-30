using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Unity.VisualScripting;

public class Flashcard : MonoBehaviour
{
    [Header("Kart Üzləri")]
    public GameObject frontFace;
    public GameObject backFace;

    [Header("Ön Üz (Front) Elementləri")]
    public Image frontImage;           // Raund 1 üçün şəkil
    public TextMeshProUGUI frontText;  // Raund 2 və 3 üçün mətn

    [Header("Arxa Üz (Back) Elementləri")]
    public TextMeshProUGUI englishText;
    public TextMeshProUGUI translationText;
    public GameObject gemstoneIcon;    // Cassandra: Round 1-də arxa tərəfdəki daş

    [Header("Audio")]
    public AudioSource cardAudioSource;

    private bool isFlipped = false;
    private bool isAnimating = false;
    private AudioClip currentAudio;
    private GameRound currentRound;

    public void SetupCard(string en, string trans, Sprite img, AudioClip audio, GameRound round)
    {
        currentRound = round;
        currentAudio = audio;

        // Kartı başlanğıc vəziyyətinə və animasiyasını sıfıra gətiririk
        isFlipped = false;
        isAnimating = false;
        transform.DOKill();
        transform.localScale = Vector3.one;
        frontFace.SetActive(true);
        backFace.SetActive(false);

        // UI Tənzimləmələri (Raundlara görə)
        if (round == GameRound.Round1_Learn)
        {
            if (frontImage != null) { frontImage.gameObject.SetActive(true); frontImage.sprite = img; }
            if (frontText != null) frontText.text = en.ToUpper();
            if (gemstoneIcon != null) gemstoneIcon.SetActive(true);

            // Arxa tərəf: Tərcümə və İngiliscə
            if (englishText != null) { englishText.gameObject.SetActive(true); englishText.text = en.ToUpper(); }
            if (translationText != null) { translationText.gameObject.SetActive(true); translationText.text = trans.ToUpper(); }
        }
        else if (round == GameRound.Round2_Native)
        {
            if (frontImage != null) { frontImage.gameObject.SetActive(true); frontImage.sprite = img; }
            if (frontText != null) frontText.text = en.ToUpper();
            if (gemstoneIcon != null) gemstoneIcon.SetActive(false);

            cardAudioSource.Stop();
            cardAudioSource.PlayOneShot(currentAudio);

            // Arxa tərəf (Cavab): Yalnız Tərcümə sözü görünsün (İngiliscəyə ehtiyac yoxdur, çünki öndə idi)
            if (englishText != null) englishText.gameObject.SetActive(false);
            if (translationText != null) { translationText.gameObject.SetActive(true); translationText.text = trans.ToUpper(); }
        }
        else // Round3_English
        {
            if (frontImage != null) { frontImage.gameObject.SetActive(true); frontImage.sprite = img; }
            if (frontText != null) frontText.text = trans.ToUpper(); // Ön tərəf xarici dildə
            if (gemstoneIcon != null) gemstoneIcon.SetActive(false);

            // Arxa tərəf (Cavab): Yalnız İngiliscə söz görünsün
            if (englishText != null) { englishText.gameObject.SetActive(true); translationText.text = en.ToUpper(); }
            //if (translationText != null) translationText.gameObject.SetActive(false);
        }

        // Round 1-də kart ekrana gələn kimi səsi oxut
        if (round == GameRound.Round1_Learn) PlayPronunciation();
    }

    public void OnCardClicked()
    {
        // Raund 2 və 3-də oyunçu karta basaraq çevirə bilməz
        if (isAnimating || currentRound != GameRound.Round1_Learn) return;
        FlipCard();
    }

    public void FlipCard()
    {
        if (isAnimating) return;
        isAnimating = true;

        // AudioManager varsa səs çal
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.FlipCard);

        transform.DOScaleX(0, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
        {
            isFlipped = !isFlipped;
            frontFace.SetActive(!isFlipped);
            backFace.SetActive(isFlipped);

            // Arxa tərəf açılanda səsi təkrar çal
            if (!isFlipped && currentRound == GameRound.Round1_Learn) PlayPronunciation();
            else if(!isFlipped && currentRound == GameRound.Round2_Native) PlayPronunciation();
            else if (!isFlipped && currentRound == GameRound.Round3_English) PlayPronunciation();

            transform.DOScaleX(1, 0.2f).SetEase(Ease.OutQuad).OnComplete(() =>
            {
                isAnimating = false;
            });
        });
    }

    public void PlayPronunciation()
    {
        if (currentAudio != null && cardAudioSource != null )
        {
            cardAudioSource.Stop();
            cardAudioSource.PlayOneShot(currentAudio);
        }
    }
}