using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace Level_1
{
    public class AudioManager_OLD : MonoBehaviour
    {
    public static AudioManager_OLD Instance;

    [Header("Music")]
    [SerializeField] AudioSource musicSource;

    [Header("SFX")]
    [SerializeField] AudioSource sfxPrefab;
    [SerializeField] int poolSize = 10;

    Queue<AudioSource> sfxPool = new Queue<AudioSource>();
    [SerializeField] SoundData backgroundMusic;

    [SerializeField] GameObject masterSlider;
    [SerializeField] GameObject SFXSlider;
    [SerializeField] GameObject musicSlider;
    
    [SerializeField] AudioSource SFXSorce;
    [SerializeField] AudioSource musicSorce;

    float sfxVolume = 1f;


    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        //DontDestroyOnLoad(gameObject);
        CreatePool();
    }


    void Start()
    {
        PlayMusic();
    }

    public void ChangeMasterVolume()
    {
        float value = masterSlider.GetComponent<Slider>().value;
        AudioListener.volume = value;       // apply volume
    }
    public void ChangeSFXVolume()
    {
        sfxVolume = SFXSlider.GetComponent<Slider>().value;
    }
    public void ChangeMusicVolume()
    {
        musicSorce.volume = musicSlider.GetComponent<Slider>().value;
    }
    void CreatePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            AudioSource source = Instantiate(sfxPrefab, transform);
            source.gameObject.SetActive(false);
            sfxPool.Enqueue(source);
        }
    }

    AudioSource GetSFXSource()
    {
        AudioSource source = sfxPool.Dequeue();
        sfxPool.Enqueue(source);
        return source;
    }

    // ------------------ PUBLIC API ------------------

    public void PlaySFX(SoundData sound)
    {
        AudioSource source = GetSFXSource();
        source.clip = sound.clip;
        source.volume = sound.volume * sfxVolume; 
        source.pitch = sound.pitch;
        source.loop = sound.loop;

        source.gameObject.SetActive(true);
        source.Play();

        if (!sound.loop)
            StartCoroutine(DisableAfterPlay(source));
    }

    public void StopSFX(SoundData sound)
    {
        AudioSource source = GetSFXSource();
        source.clip = sound.clip;
        source.Stop();

    }

    public void PlayMusic()
    {
        musicSource.clip = backgroundMusic.clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopBackgroundMusic()
    {
        musicSource.clip = backgroundMusic.clip;
        musicSource.Stop();
    }

    System.Collections.IEnumerator DisableAfterPlay(AudioSource source)
    {
        yield return new WaitForSeconds(source.clip.length);
        source.gameObject.SetActive(false);
    }
    }
}
