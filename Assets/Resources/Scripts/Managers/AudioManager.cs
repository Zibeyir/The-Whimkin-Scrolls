using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 1. S?s adlar?n? bura ?lav? et (Enum)
public enum SoundType
{
    Hello,
    Click,
    Correct,
    Wrong,
    FlipCard,
    LevelUp,
    TokenEarned,
    DialoguePop
}

[System.Serializable]
public class SoundMapping
{
    public SoundType soundType; // Enum seçimi
    public AudioClip clip;      // S?s fayl?
    [Range(0f, 1f)] public float volume = 1f; // H?r s?s üçün öz?l s?s s?viyy?si
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("S?s Siyah?s?")]
    public List<SoundMapping> soundList;

    private AudioSource sfxSource;

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // S?hn? d?yi??nd? s?s k?silm?sin
        }
        else
        {
            Destroy(gameObject);
        }

        // S?sl?ri çalmaq üçün AudioSource komponentini ?lav? edirik
        sfxSource = gameObject.AddComponent<AudioSource>();
    }

    // Ba?qa skriptl?rd?n ça??ralacaq ?sas funksiya
    public void PlaySFX(SoundType type)
    {
        // Siyah?da h?min enum-a uy?un s?si axtar?r?q
        SoundMapping s = soundList.Find(x => x.soundType == type);

        if (s != null && s.clip != null)
        {
            // S?si çal?r?q (üst-üst? dü?? bilsin dey? PlayOneShot istifad? edirik)
            sfxSource.PlayOneShot(s.clip, s.volume);
        }
        else
        {
            Debug.LogWarning("AudioManager: " + type + " üçün s?s fayl? tap?lmad?!");
        }
    }
}