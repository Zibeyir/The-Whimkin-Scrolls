using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class StartScreenGameManager : MonoBehaviour
{
    public static StartScreenGameManager Instance;
    public AudioSource BGAudio;
    public Button MikeButton;
    public Animator MikeAnimator;
    public CanvasGroup languageCG;
    public CanvasGroup characterCG;
    public CanvasGroup blurCG;

    public float fadeDuration = 0.5f;
    public float startDelay = 2.0f;

    private PlayerData currentData;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        currentData = SaveSystem.Load();

        // ŞƏRT: hasSeenIntro = Qeydiyyat (Ad/Dil) bitibmi?
        if (currentData.hasSeenIntro)
        {
            SkipSetup();
        }
        else
        {
            LampyMap.Instance.FlyToPoint(0);
            HideAllInstant();
            DOVirtual.DelayedCall(startDelay, () => {
                StartSelectionSequence();
            });
        }
        // İcazəni bir dəfə al — növbəti scenelər üçün hazır olsun
       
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
        HideAllInstant();
    }

    public void SelectLanguage(int lang)
    {
        currentData.selectedLanguage = lang;
        SaveSystem.Save(currentData);

        FadeOut(languageCG, () => {
            FadeIn(characterCG);
        });
    }

    public void SelectCharacter(string charID)
    {
        int id = 0;
        int.TryParse(charID, out id);

        currentData.characterID = id;
        currentData.hasSeenIntro = true; // QEYDİYYAT BİTDİ
        SaveSystem.Save(currentData);

        FadeOut(characterCG);
        FadeOut(blurCG, () => {
            // Xəritəyə xəbər veririk ki, qeydiyyat panelləri bağlandı, dialoqu başlada bilərsən
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CheckAndStartIntro();
            }
        });

        BGAudio.volume = 1f;
        MikeButton.interactable = true;
        MikeAnimator.SetTrigger("Hello");
    }

    #region DOTween Helpers
    private void FadeIn(CanvasGroup cg) { cg.gameObject.SetActive(true); cg.DOFade(1, fadeDuration).From(0); cg.interactable = true; cg.blocksRaycasts = true; }
    private void FadeOut(CanvasGroup cg, System.Action onComplete = null) { cg.interactable = false; cg.blocksRaycasts = false; cg.DOFade(0, fadeDuration).OnComplete(() => { cg.gameObject.SetActive(false); onComplete?.Invoke(); }); }
    private void HideAllInstant() { HideInstant(languageCG); HideInstant(characterCG); HideInstant(blurCG); }
    private void HideInstant(CanvasGroup cg) { cg.alpha = 0; cg.interactable = false; cg.blocksRaycasts = false; cg.gameObject.SetActive(false); }
    #endregion
}