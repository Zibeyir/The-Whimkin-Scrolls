using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class JSONManager : MonoBehaviour
{
    //public static JSONManager Instance { get; private set; }

    //string pathGameData;
    //string pathSettings;

    //private void Awake()
    //{
    //    if (Instance != null && Instance != this)
    //    {
    //        Destroy(this);
    //    }
    //    else
    //    {
    //        Instance = this;
    //    }

    //    pathGameData = Application.persistentDataPath + "/GameData.json";
    //    pathSettings = Application.persistentDataPath + "/Settings.json";
    //}

    //public void SaveJSON()
    //{
    //    File.WriteAllText(pathGameData, JsonUtility.ToJson(GameManager.Instance));
    //    File.WriteAllText(pathSettings, JsonUtility.ToJson(SettingsManager.Instance));

    //}

    //public void SaveGameSettings()
    //{
    //    Debug.Log(JsonUtility.ToJson(SettingsManager.Instance));
    //    File.WriteAllText(pathSettings, JsonUtility.ToJson(SettingsManager.Instance));
        
    //}

    //public void LoadGameData()
    //{
    //    if (File.Exists(pathSettings))
    //    {
    //        Debug.Log("loading audio preferences");
    //        string jsonReadSettingsData = File.ReadAllText(pathSettings);
    //        SettingsManagerData settingsManager = JsonUtility.FromJson<SettingsManagerData>(jsonReadSettingsData);
    //        SettingsManager.Instance.LoadDataFrom(settingsManager);
    //    }

    //    if (File.Exists(pathGameData))
    //    {
    //        Debug.Log("loading game data");
    //        string jsonReadGameData = File.ReadAllText(pathGameData);
    //        GameManagerData gameManager = JsonUtility.FromJson<GameManagerData>(jsonReadGameData);
    //        GameManager.Instance.LoadDataFrom(gameManager);

    //    }
    //}



}
