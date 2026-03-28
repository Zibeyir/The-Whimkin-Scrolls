using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsManagerData
{
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.7f;
    public float voVolume = 0.7f;
}


public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance;

    public AudioMixer audioMixer;

    public float musicVolume = 0.7f;
    public float sfxVolume = 0.7f;
    public float voVolume = 0.7f;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider voSlider;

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

    public void SetMusicVolume(float volume)
    {
        // Həmişə minimum 0.0001f qoyuruq ki, Log10 xəta verməsin
        float dB = Mathf.Log10(Mathf.Max(0.0001f, volume)) * 20f;
        audioMixer.SetFloat("musicVolume", dB);
        musicVolume = volume;
    }

    public void SetSFXVolume(float volume)
    {
        float dB = Mathf.Log10(Mathf.Max(0.0001f, volume)) * 20f;
        audioMixer.SetFloat("sFXVolume", dB);
        sfxVolume = volume;
    }

    public void SetVOVolume(float volume)
    {
        float dB = Mathf.Log10(Mathf.Max(0.0001f, volume)) * 20f;
        audioMixer.SetFloat("voVolume", dB);
        voVolume = volume;
    }

    public void LoadDataFrom(SettingsManagerData JSONData)
    {
        //retrieve data
        musicVolume = JSONData.musicVolume;
        sfxVolume = JSONData.sfxVolume;
        voVolume = JSONData.voVolume;

        //set volume in audio mixer
        SetVOVolume(voVolume);
        SetMusicVolume(musicVolume);
        SetSFXVolume(sfxVolume);

        //set the slider data
        musicSlider.value = musicVolume;
        sfxSlider.value = sfxVolume;
        voSlider.value = voVolume;
    }
}
