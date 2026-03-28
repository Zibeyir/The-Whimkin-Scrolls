using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class Flashcard : MonoBehaviour
{
    [Header("Kart Üzləri")]
    public GameObject frontFace;
    public GameObject backFace;

    [Header("Ön Üz (Front) Elementləri")]
    public Image frontImage;       // Raund 1 üçün şəkil
    public TextMeshProUGUI frontText; // Raund 2 və 3 üçün mətn

    [Header("Arxa Üz (Back) Elementləri")]
    public TextMeshProUGUI englishText;
    public TextMeshProUGUI translationText;

    [Header("Səs")]
    public Button audioButton;
    public AudioSource cardAudioSource;

    private bool isFlipped = false;
    private bool isAnimating = false;
    private AudioClip currentPronunciation;
    private GameRound currentRound;

    public void SetupCard(string englishWord, string translatedWord, Sprite img, AudioClip audio, GameRound round)
    {
        currentRound = round;
        currentPronunciation = audio;

        // Raund məntiqinə görə Ön Üzü (Front) tənzimləyirik
        if (round == GameRound.Round1_Learn)
        {
            FrontImageSet(true);
            //if (frontText != null) frontText.gameObject.SetActive(false);
            frontImage.sprite = img;
            frontText.text = englishWord.ToUpper();

        }
        else if (round == GameRound.Round2_Native)
        {
            FrontImageSet(false);
            if (frontText != null)
            {
                FrontImageSet(true);
                frontText.text = englishWord.ToUpper();
            }
        }
        else if (round == GameRound.Round3_English)
        {
            FrontImageSet(false);
            if (frontText != null)
            {
                FrontImageSet(true);

                frontText.text = translatedWord.ToUpper();
            }
        }

        // Arxa üz (Cavablar) həmişə hər iki sözü göstərir
        englishText.text = englishWord.ToUpper();
        translationText.text = translatedWord.ToUpper();

        //if (audioButton != null)
        //{
        //    audioButton.onClick.RemoveAllListeners();
        //    audioButton.onClick.AddListener(PlayPronunciation);
        //}

        // Kartı başlanğıc vəziyyətinə qaytarırıq
        frontFace.SetActive(true);
        backFace.SetActive(false);
        transform.localScale = Vector3.one;
        isFlipped = false;
        isAnimating = false;
        // Raund 1-də kart gələn kimi səsi avtomatik oxut!
        if (round == GameRound.Round1_Learn)
        {
            PlayPronunciation();
        }
    }
    public void FrontImageSet(bool set)
    {
        if (frontImage != null)
            frontImage.gameObject.SetActive(set);
    }

    // UI düyməsi (Button) olaraq kartın özünə bağlanmalıdır
    public void OnCardClicked()
    {
        // Raund 2 və 3-də oyunçu karta basaraq çevirə bilməz, Quiz düymələri çevirəcək!
        if (isAnimating || currentRound != GameRound.Round1_Learn) return;
        FlipCard();
    }

    public void FlipCard()
    {
        AudioManager.Instance.PlaySFX(SoundType.FlipCard);
        //if (isFlipped) return;
        isAnimating = true;

        // DOTween ilə 3D çevrilmə effekti
        transform.DOScaleX(0, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
        {
            isFlipped = !isFlipped;

            frontFace.SetActive(!isFlipped);
            backFace.SetActive(isFlipped);

            // Tərcümə üzü açılanda səsi çalırıq
            if (isFlipped) PlayPronunciation();

            transform.DOScaleX(1, 0.2f).SetEase(Ease.OutQuad).OnComplete(() =>
            {
                isAnimating = false;

                // Manager-ə xəbər veririk (İrəli düyməsini göstərmək üçün)
                if (isFlipped && OracleCardsManager.Instance != null)
                    OracleCardsManager.Instance.OnCardFlipped();
            });
        });
    }

    public void PlayPronunciation()
    {
        if (currentPronunciation != null && cardAudioSource != null)
        {
            cardAudioSource.Stop();
            cardAudioSource.PlayOneShot(currentPronunciation);
        }
    }
}