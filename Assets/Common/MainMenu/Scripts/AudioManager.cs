using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource; 

    [Header("UI (optional)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Image muteImage;      
    public Sprite spriteMuted;   
    public Sprite spriteUnmuted; 

    // runtime state
    private bool isMuted = false;
    private float savedMaster = 1f; 

    // PlayerPrefs keys
    const string KEY_MASTER = "master_volume";
    const string KEY_MUSIC = "music_volume";
    const string KEY_SFX = "sfx_volume";
    const string KEY_MUTED = "muted";

    // Audio Mixer parameter names
    const string MIXER_MASTER = "Master";
    const string MIXER_MUSIC = "Music";
    const string MIXER_SFX = "SFX";

    void Awake()
    {
        // Singleton pattern with persistence across scenes
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        float master = PlayerPrefs.GetFloat(KEY_MASTER, 1f);
        float music = PlayerPrefs.GetFloat(KEY_MUSIC, 1f);
        float sfx = PlayerPrefs.GetFloat(KEY_SFX, 1f);
        isMuted = PlayerPrefs.GetInt(KEY_MUTED, 0) == 1 ? true : false;

        if (masterSlider != null)
        {
            masterSlider.value = master;
            masterSlider.onValueChanged.RemoveAllListeners();
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        if (musicSlider != null)
        {
            musicSlider.value = music;
            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = sfx;
            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        if (musicSource != null) musicSource.volume = music;
        if (sfxSource != null) sfxSource.volume = sfx;

        savedMaster = master;
        AudioListener.volume = isMuted ? 0f : savedMaster;

        UpdateMuteSprite();
    }

    public void SetMasterVolume(float value)
    {
        savedMaster = value;
        if (!isMuted)
            AudioListener.volume = savedMaster;

        // Update mixer if available
        if (audioMixer != null)
        {
            float dbValue = value > 0.0001f ? 20f * Mathf.Log10(value) : -80f;
            audioMixer.SetFloat(MIXER_MASTER, dbValue);
        }

        PlayerPrefs.SetFloat(KEY_MASTER, value);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        if (musicSource != null)
            musicSource.volume = value;

        // Update mixer if available
        if (audioMixer != null)
        {
            float dbValue = value > 0.0001f ? 20f * Mathf.Log10(value) : -80f;
            audioMixer.SetFloat(MIXER_MUSIC, dbValue);
        }

        PlayerPrefs.SetFloat(KEY_MUSIC, value);
        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float value)
    {
        if (sfxSource != null)
            sfxSource.volume = value;

        // Update mixer if available
        if (audioMixer != null)
        {
            float dbValue = value > 0.0001f ? 20f * Mathf.Log10(value) : -80f;
            audioMixer.SetFloat(MIXER_SFX, dbValue);
        }

        PlayerPrefs.SetFloat(KEY_SFX, value);
        PlayerPrefs.Save();
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        if (isMuted)
        {
            AudioListener.volume = 0f;
        }
        else
        {
            AudioListener.volume = savedMaster;
        }

        PlayerPrefs.SetInt(KEY_MUTED, isMuted ? 1 : 0);
        PlayerPrefs.Save();

        UpdateMuteSprite();
    }

    private void UpdateMuteSprite()
    {
        if (muteImage == null) return;

        if (isMuted)
        {
            if (spriteMuted != null) muteImage.sprite = spriteMuted;
        }
        else
        {
            if (spriteUnmuted != null) muteImage.sprite = spriteUnmuted;
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }

    // Compatibility method for Level_4
    public void PlayOneShot(AudioClip clip, float volumeScale = 1f)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, volumeScale);
        }
    }

    // Compatibility method for Level_4
    public void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }
    }

    // Compatibility method for Level_1 (with SoundData)
    public void PlaySFX(object soundData)
    {
        // This handles SoundData from Level_1 via reflection
        if (soundData == null) return;
        
        var type = soundData.GetType();
        var clipField = type.GetField("clip");
        var volumeField = type.GetField("volume");
        var pitchField = type.GetField("pitch");
        
        if (clipField != null && sfxSource != null)
        {
            AudioClip clip = clipField.GetValue(soundData) as AudioClip;
            float volume = volumeField != null ? (float)volumeField.GetValue(soundData) : 1f;
            float pitch = pitchField != null ? (float)pitchField.GetValue(soundData) : 1f;
            
            if (clip != null)
            {
                float originalPitch = sfxSource.pitch;
                sfxSource.pitch = pitch;
                sfxSource.PlayOneShot(clip, volume);
                sfxSource.pitch = originalPitch;
            }
        }
    }

    public void PlayMusic(AudioClip musicClip = null)
    {
        if (musicSource == null) return;

        if (musicClip != null)
        {
            musicSource.clip = musicClip;
        }

        if (!musicSource.isPlaying)
        {
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    public void StopBackgroundMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void RefreshUIBindings()
    {
        if (masterSlider != null) masterSlider.value = PlayerPrefs.GetFloat(KEY_MASTER, 1f);
        if (musicSlider != null) musicSlider.value = PlayerPrefs.GetFloat(KEY_MUSIC, 1f);
        if (sfxSlider != null) sfxSlider.value = PlayerPrefs.GetFloat(KEY_SFX, 1f);
        isMuted = PlayerPrefs.GetInt(KEY_MUTED, 0) == 1;
        savedMaster = PlayerPrefs.GetFloat(KEY_MASTER, 1f);
        AudioListener.volume = isMuted ? 0f : savedMaster;
        UpdateMuteSprite();
    }
}