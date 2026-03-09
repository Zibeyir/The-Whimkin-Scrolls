using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

public class CharacterCreationUI : MonoBehaviour
{
	//[SerializeField] MainMenu mainMenu;

    [Header("UI References")]
	public Button leftButton;
	public Button rightButton;
	public Image portraitDisplay;
	public TMP_InputField nameField; // Cambia a TMP_InputField si usas TextMeshPro
	public Button diceButton;
	public Button confirmButton;
	public Button cancelButton;
	public CharacterImage characterImage;
	[SerializeField] List<Sprite> portraits;
	//private List<string> portraitPaths;
	private int currentIndex = 0;

	private string[] randomNames = {
		"Eldan", "Nyssa", "Thalor", "Krynn", "Maelis",
		"Rovek", "Ylira", "Faelar", "Sorwyn", "Liora"
	};

	void Start()
	{
        //portraitPaths = new List<string>
        //{
        //	"Resources/UI/Portraits/orc_m",
        //	"Resources/UI/Portraits/orc_f",
        //	"Resources/UI/Portraits/elf_m",
        //	"Resources/UI/Portraits/elf_f",
        //	"Resources/UI/Portraits/gnome",
        //	"Resources/UI/Portraits/bunny",
        //	"Resources/UI/Portraits/human_m",
        //	"Resources/UI/Portraits/human_f",
        //	"Resources/UI/Portraits/whimkin",
        //	"Resources/UI/Portraits/faun"
        //};

        // Cargar sprites desde Resources
        //foreach (string path in portraitPaths)
        //{
        //	Sprite sprite = Resources.Load<Sprite>(path);
        //	if (sprite != null)
        //		portraits.Add(sprite);
        //}

        UpdatePortrait();

		// Conectar botones
		//leftButton.onClick.AddListener(OnLeftPressed);
		//rightButton.onClick.AddListener(OnRightPressed);
		//diceButton.onClick.AddListener(OnDicePressed);
		//confirmButton.onClick.AddListener(OnConfirmPressed);
		//cancelButton.onClick.AddListener(OnCancelPressed);
	}

	public void OnLeftPressed()
	{
		currentIndex = (currentIndex - 1 + portraits.Count) % portraits.Count;
		UpdatePortrait();
	}

	public void OnRightPressed()
	{
		currentIndex = (currentIndex + 1) % portraits.Count;
		UpdatePortrait();
	}

	public void UpdatePortrait()
	{
		if (portraits.Count > 0)
			portraitDisplay.sprite = portraits[currentIndex];
	}

	public void OnDicePressed()
	{
		nameField.text = randomNames[Random.Range(0, randomNames.Length)];
	}

	public void OnConfirmPressed()
	{
		string enteredName = nameField.text.Trim();

		if (string.IsNullOrEmpty(enteredName))
			enteredName = randomNames[Random.Range(0, randomNames.Length)];

		//string selectedPortraitPath = portraitPaths[currentIndex];

		// Guardado simple con PlayerPrefs (equivalente básico a SettingsManager)
		PlayerPrefs.SetString("CharacterName", enteredName);
        PlayerPrefs.SetInt("CharacterImage", currentIndex);

        //PlayerPrefs.SetString("CharacterPortrait", selectedPortraitPath);
        PlayerPrefs.Save();

		Debug.Log("✔ Nombre guardado: " + enteredName);
		//Debug.Log("✔ Retrato guardado: " + selectedPortraitPath);

		//gameObject.SetActive(false); // equivalente a visible = false

        StartScreenGameManager.Instance.SelectCharacter(enteredName);
		characterImage.ChangeImage();
        GameManager.Instance.firstTime = false;
    }

	public void OnCancelPressed()
	{
        //GameManager.Instance.OpenScene((int)Scenes.START);
        //gameObject.SetActive(false); 
        StartScreenGameManager.Instance.SelectCharacter("Eldan");
    }
}
