using UnityEngine;
using UnityEngine.UI;
using DG.Tweening; // DOTween kitabxanası


public class StartScreenGameManager : MonoBehaviour
{

    // Singleton Instance
    public static StartScreenGameManager Instance;
    public AudioSource BGAudio;
    [Header("Mike")]
    public Button MikeButton;
    public Animator MikeAnimator;
    [Header("Canvas Qrupları")]
    public CanvasGroup languageCG;
    public CanvasGroup characterCG;
    public CanvasGroup blurCG;

    [Header("Ayarlar")]
    public float fadeDuration = 0.5f;
    public float startDelay = 2.0f; // Kənardan (Inspector-dan) təyin olunan saniyə

    private void Awake()
    {
        // Singleton quraşdırılması
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // Əgər oyunçu artıq hər şeyi seçibsə (SetupComplete yoxlanışı)
        if (PlayerPrefs.HasKey("IsSetupComplete") && PlayerPrefs.GetInt("IsSetupComplete") == 10)
        {

            SkipSetup();
        }
        else
        {
            LampyMap.Instance.FlyToPoint(0);
            // Seçim edilməyibsə, təyin olunan saniyə qədər gözlə və başla
            HideAllInstant();
            DOVirtual.DelayedCall(startDelay, () => {
                StartSelectionSequence();
            });
        }
    }
    void MikeSet(bool set)
    {

    }
    private void StartSelectionSequence()
    {
        MikeButton.interactable = false;
        BGAudio.volume = 0.6f;
        FadeIn(blurCG);
        FadeIn(languageCG);
    }

    private void SkipSetup()
    {
        MikeButton.interactable = true;
        //MikeAnimator.SetTrigger("Hello");

        HideAllInstant();
        Debug.Log("İstifadəçi əvvəl seçim edib, birbaşa xəritə açıldı.");
    }

    // DİL SEÇİMİ (Başqa skriptdən cağırmaq üçün public)
    public void SelectLanguage(int lang)
    {
        PlayerPrefs.SetInt("SelectedLanguage", lang);
        Debug.Log("Select Language");
        FadeOut(languageCG, () => {
            FadeIn(characterCG);
        });
    }

    // XARAKTER SEÇİMİ
    public void SelectCharacter(string charID)
    {
        PlayerPrefs.SetString("SelectedCharacter", charID);
        // Quraşdırmanın bitdiyini qeyd edirik
        PlayerPrefs.SetInt("IsSetupComplete", 1);
        PlayerPrefs.Save();

        FadeOut(characterCG);
        FadeOut(blurCG, () => {
        });
        BGAudio.volume = 1f;
        MikeButton.interactable = true;
        MikeAnimator.SetTrigger("Hello");
    }

    #region DOTween Helpers
    private void FadeIn(CanvasGroup cg)
    {
        Debug.Log("Fade In");
        cg.gameObject.SetActive(true);
        cg.DOFade(1, fadeDuration).From(0);
        cg.interactable = true;
        cg.blocksRaycasts = true;
    }

    private void FadeOut(CanvasGroup cg, System.Action onComplete = null)
    {
        cg.interactable = false;
        cg.blocksRaycasts = false;
        cg.DOFade(0, fadeDuration).OnComplete(() => {
            cg.gameObject.SetActive(false);
            onComplete?.Invoke();
        });
    }

    private void HideAllInstant()
    {
        HideInstant(languageCG);
        HideInstant(characterCG);
        HideInstant(blurCG);
    }

    private void HideInstant(CanvasGroup cg)
    {
        cg.alpha = 0;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        cg.gameObject.SetActive(false);
    }
    #endregion

}
