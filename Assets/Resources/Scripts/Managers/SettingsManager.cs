using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance;

    public AudioMixer audioMixer;

    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider voSlider;

    private PlayerData currentData;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    // 🔥 DÜZƏLİŞ 1: Start yerinə OnEnable istifadə edirik.
    // Beləliklə, settings paneli hər dəfə açılanda (açılıb-bağlanmasından asılı olmayaraq) 
    // JSON-dan ən son məlumatları oxuyacaq.
    private void OnEnable()
    {
        currentData = SaveSystem.Load();

        if (musicSlider != null)
        {
            musicSlider.value = currentData.musicVolume;
            ApplyMusicVolume(currentData.musicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = currentData.sfxVolume;
            ApplySFXVolume(currentData.sfxVolume);
        }
    }

    // 🔥 DÜZƏLİŞ 2: Panel hər dəfə bağlananda (SetActive false olanda) 
    // məlumatları avtomatik JSON faylına qeyd edirik.
    private void OnDisable()
    {
        if (currentData != null)
        {
            SaveSystem.Save(currentData);
            Debug.Log("Ayarlar bağlandığı üçün avtomatik yadda saxlanıldı.");
        }
    }

    public void OnMusicSliderChanged(float volume)
    {
        currentData.musicVolume = volume;
        ApplyMusicVolume(volume);
    }

    public void OnSFXSliderChanged(float volume)
    {
        currentData.sfxVolume = volume;
        ApplySFXVolume(volume);
    }
    public void OnVoliderChanged(float volume)
    {
  
    }
    private void ApplyMusicVolume(float volume)
    {
        // 0-1 arası dəyəri desibelə çeviririk (-80 ilə 20 arası)
        float dB = Mathf.Log10(Mathf.Max(0.0001f, volume)) * 20f;
        audioMixer.SetFloat("musicVolume", dB);
    }

    private void ApplySFXVolume(float volume)
    {
        float dB = Mathf.Log10(Mathf.Max(0.0001f, volume)) * 20f;
        audioMixer.SetFloat("sFXVolume", dB);
    }
}