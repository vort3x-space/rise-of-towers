using System.Collections.Generic;
using UnityEngine;

public class VoiceManager : MonoBehaviour
{
    public static VoiceManager Instance;

    public AudioSource effectSource; // Ses efektleri i�in AudioSource
    public AudioSource musicSource; // M�zik i�in AudioSource

    public AudioClip backgroundMusic; // Arka plan m�zi�i

    public List<AudioClip> clips = new List<AudioClip>();
    public List<AudioClip> ui_clips = new List<AudioClip>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            effectSource.volume = 0.5f;
            musicSource.volume = 0.45f;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {


        MenuMusic();
    }

    // Arka plan m�zi�i oynat
    public void PlayMusic()
    {
        musicSource.clip = backgroundMusic;
        
        musicSource.loop = true; // M�zi�i d�ng�ye al
        musicSource.Play();
    }

    public void MenuMusic()
    {
        musicSource.clip = backgroundMusic;
        musicSource.loop = true; // M�zi�i d�ng�ye al
        musicSource.Play();
    }

    // M�zi�i durdur
    public void StopMusic()
    {
        musicSource.Stop();
    }

    // Ses efektleri oynat
    public void PlaySoundEffect(int clipIndex)
    {
        effectSource.PlayOneShot(clips[clipIndex]);
    }
    public void UI_PlaySoundEffect(int clipIndex, float volume)
    {
        effectSource.volume = volume;
        effectSource.PlayOneShot(ui_clips[clipIndex]);
    }
    // Ses efekti durdur
    public void StopSoundEffects()
    {
        effectSource.Stop();
    }

    public void MuteAudio()
    {
        effectSource.mute = true;
    }
    public void MuteMusic()
    {
        musicSource.mute = true;
    }
    public void UnMuteAudio()
    {
        effectSource.mute = false;
    }
    public void UnMuteMusic()
    {
        musicSource.mute = false;
    }
}