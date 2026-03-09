using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro istifadə etmək üçündür
using UnityEngine.SceneManagement;

public class CharacterSelection : MonoBehaviour
{
    [Header("UI Elementləri")]
    [SerializeField] private Image portraitDisplay;
    [SerializeField] private TextMeshProUGUI nameField; // Əgər köhnə InputField istifadə edirsinizsə, sadəcə InputField yazın
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button diceButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    [Header("Məlumatlar")]
    [SerializeField] private Sprite[] portraits; // Portret şəkillərini Inspector-dan bura sürükləyin

    private int currentIndex = 0;

    private string[] randomNames = new string[]
    {
        "Eldan", "Nyssa", "Thalor", "Krynn", "Maelis",
        "Rovek", "Ylira", "Faelar", "Sorwyn", "Liora"
    };

    private void Start()
    {
        // Düymələrə klikləmə (onClick) hadisələrini bağlayırıq
        leftButton.onClick.AddListener(OnLeftPressed);
        rightButton.onClick.AddListener(OnRightPressed);
        diceButton.onClick.AddListener(OnDicePressed);
        confirmButton.onClick.AddListener(OnConfirmPressed);
        cancelButton.onClick.AddListener(OnCancelPressed);

        // Ekran açılanda ilk portreti göstər
        UpdatePortrait();
    }

    private void OnLeftPressed()
    {
        currentIndex--;
        if (currentIndex < 0)
        {
            currentIndex = portraits.Length - 1;
        }
        UpdatePortrait();
    }

    private void OnRightPressed()
    {
        currentIndex = (currentIndex + 1) % portraits.Length;
        UpdatePortrait();
    }

    private void UpdatePortrait()
    {
        if (portraits.Length > 0)
        {
            portraitDisplay.sprite = portraits[currentIndex];
        }
    }

    private void OnDicePressed()
    {
        int randomIndex = Random.Range(0, randomNames.Length);
        nameField.text = randomNames[randomIndex];
    }

    private void OnConfirmPressed()
    {
        string enteredName = nameField.text.Trim();

        // Əgər ad sahəsi boşdursa, təsadüfi bir ad təyin et
        if (string.IsNullOrEmpty(enteredName))
        {
            enteredName = randomNames[Random.Range(0, randomNames.Length)];
        }

        // Godot-dakı SettingsManager.save_character əvəzinə öz qeyd etmə sisteminizi bura yazın
        // Məsələn: PlayerPrefs və ya öz SaveManager sinifiniz
        // SaveManager.SaveCharacter(enteredName, currentIndex);

        Debug.Log("✔️ Ad yadda saxlanıldı: " + enteredName);
        Debug.Log("✔️ Portret indeksi yadda saxlanıldı: " + currentIndex);

        // Ekranı gizlədir (Godot-dakı visible = false kimi)
        // Əgər tamamilə silmək istəyirsinizsə Destroy(gameObject); istifadə edin
        gameObject.SetActive(false);
    }

    private void OnCancelPressed()
    {
        // Godot-dakı change_scene_to_file əvəzi
        SceneManager.LoadScene("StartScreen");
    }
}