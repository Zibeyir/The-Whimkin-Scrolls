using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManagerData
{
    public bool firstTime;
}

public class GameManager : MonoBehaviour
{
    //Singleton
    public static GameManager Instance { get; private set; }

    // save system
    public bool firstTime;


    // scenes and fader
    public Scenes currentScene;
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] float fadeDuration = 3.0f;
    [SerializeField] public List<GameObject> Locks;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
        }
        else
        {
            Instance = this;
        }
    }

    void Start()
    {
        FadeOut();

        //JSONManager.Instance.LoadGameData(); //TODO quitar comentario cuando el sistema de guardado funcione
    }

    void Update()
    {

    }


    public void OpenScene(int scene)
    {
        if ((scene == 1)||PlayerPrefs.GetInt("DialogueFace", 0) == 1)
        {
            currentScene = (Scenes)scene;
            StartCoroutine(FadeIn(scene));
        }

    }
    public void OpenWorkShopScene()
    {
        if (!Locks[0].activeSelf)
        {
            currentScene = (Scenes)2;
            StartCoroutine(FadeIn(2));
        }

    }
    #region ScreenFader

    IEnumerator FadeIn(int scene)
    {
        // Fade a negro
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, canvasGroup.alpha, 0, fadeDuration));

        // Cargar escena
        SceneManager.LoadScene(scene);
    }

    void FadeOut()
    {
        Debug.Log("fading out");
        canvasGroup.alpha = 0;
        StartCoroutine(FadeCanvasGroup(canvasGroup, canvasGroup.alpha, 1, fadeDuration));
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float start, float end, float duration)
    {
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            cg.alpha = Mathf.Lerp(start, end, elapsedTime / duration);
            yield return null;
        }

        cg.alpha = end;
    }

    #endregion



    public void MikaOpenDialog()
    {

    }

    #region

    public void LoadDataFrom(GameManagerData JSONData)
    {
        firstTime = JSONData.firstTime;
    }

    #endregion
}
