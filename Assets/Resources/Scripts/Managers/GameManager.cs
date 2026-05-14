using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Scenes currentScene;
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] float fadeDuration = 3.0f;
    [SerializeField] public List<GameObject> Locks;

    private PlayerData currentData;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    void Start()
    {
        FadeOut();
        currentData = SaveSystem.Load();

        if (!currentData.hasSeenIntro) return;

        if (currentData.isWorkshopUnlocked)
        {

            if (Locks.Count > 0) Locks[0].SetActive(false);
            if (LampyMap.Instance != null) LampyMap.Instance.FlyToPoint(2);
        }
        else
        {
            // DÜZƏLİŞ: Artıq avtomatik dialoq gəlmir. Sadəcə Lampy-ni Mikanın yanına göndəririk.
            if (LampyMap.Instance != null) LampyMap.Instance.FlyToPoint(0);
        }
        if (currentScene == Scenes.WORKSHOP && !currentData.hasWorkshopIntro)
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueEnded += workshopeDoneDialogue;
                DialogueManager.Instance.StartDialogue("WS_1");
            }
        }
        SpeechToText.RequestPermissionAsync(perm =>
        {
            if (perm != SpeechToText.Permission.Granted)
                Debug.LogWarning("[SpeakButton] Mikrofon icazəsi verilmədi.");
        });
    }

    public void CheckAndStartIntro()
    {
        currentData = SaveSystem.Load();
        if (!currentData.isWorkshopUnlocked)
        {
            if (LampyMap.Instance != null) LampyMap.Instance.FlyToPoint(0);
        }
    }

    // YENİ: Bu funksiyanı Mikanın düyməsinə (Button OnClick) bağlayacaqsan!
    public void StartMikaDialogue()
    {
        // Yalnız Workshop bağlıdırsa dialoq başlasın (yəni təkrar gəlməsin)
        currentData = SaveSystem.Load();
        if (!currentData.isWorkshopUnlocked)
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueEnded += UnlockWorkshop;
                DialogueManager.Instance.StartDialogue("WM_1");
            }
        }
        
    }
    private void workshopeDoneDialogue()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.OnDialogueEnded -= workshopeDoneDialogue;

        currentData = SaveSystem.Load(); // Təzədən oxuyuruq
        currentData.hasWorkshopIntro = true;
        SaveSystem.Save(currentData);
    }

    private void UnlockWorkshop()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.OnDialogueEnded -= UnlockWorkshop;

        currentData = SaveSystem.Load(); // Təzədən oxuyuruq
        currentData.isWorkshopUnlocked = true;
        SaveSystem.Save(currentData);

        if (Locks.Count > 0)
        {
            Locks[0].SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.LevelUp);
        }

        if (LampyMap.Instance != null) LampyMap.Instance.FlyToPoint(1);
    }

    public void OpenScene(int scene)
    {
        currentScene = (Scenes)scene;
        StartCoroutine(FadeIn(scene));
    }

    public void OpenWorkShopScene()
    {
        currentData = SaveSystem.Load();
        if (currentData.isWorkshopUnlocked)
        {
            currentScene = (Scenes)2;
            StartCoroutine(FadeIn(2));
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.Click);
        }
        else
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SoundType.Wrong);
        }
    }

    #region ScreenFader
    IEnumerator FadeIn(int scene) { yield return StartCoroutine(FadeCanvasGroup(canvasGroup, canvasGroup.alpha, 0, fadeDuration)); SceneManager.LoadScene(scene); }
    void FadeOut() { canvasGroup.alpha = 0; StartCoroutine(FadeCanvasGroup(canvasGroup, canvasGroup.alpha, 1, fadeDuration)); }
    IEnumerator FadeCanvasGroup(CanvasGroup cg, float start, float end, float duration) { float elapsedTime = 0f; while (elapsedTime < fadeDuration) { elapsedTime += Time.deltaTime; cg.alpha = Mathf.Lerp(start, end, elapsedTime / duration); yield return null; } cg.alpha = end; }
    #endregion
}