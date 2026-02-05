using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Level_4_deprecated
{
    public class AudioManager_OLD : MonoBehaviour
    {
        public static AudioManager_OLD Instance;

        [Header("Audio Sources")] [Tooltip("Source for Background Music (Looping)")] [SerializeField]
        private AudioSource musicSource;

        [Tooltip("Source for 2D SFX (UI, Global sounds)")] [SerializeField]
        private AudioSource sfxSource;
        

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject); // Optional: Keep audio across scenes
            }
            else
            {
                Destroy(gameObject);
            }
        }


        public void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, position, volume);
            }
        }

        /// <summary>
        /// Plays a global 2D sound effect (UI, Time Switch, etc).
        /// </summary>
        public void PlayOneShot(AudioClip clip, float volumeScale = 1f)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip, volumeScale);
            }
        }
        
       

        /// <summary>
        /// Smoothly fades to a new music track.
        /// </summary>
        public void PlayMusic(AudioClip musicClip, float fadeDuration = 1.0f)
        {
            if (musicSource.clip == musicClip) return;
            StartCoroutine(FadeMusicRoutine(musicClip, fadeDuration));
        }

        private IEnumerator FadeMusicRoutine(AudioClip newClip, float duration)
        {
            float startVolume = musicSource.volume;

            // Fade Out
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                musicSource.volume = Mathf.Lerp(startVolume, 0, t / duration);
                yield return null;
            }

            musicSource.clip = newClip;
            musicSource.Play();

            // Fade In
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                musicSource.volume = Mathf.Lerp(0, startVolume, t / duration);
                yield return null;
            }

            musicSource.volume = startVolume;
        }
    }
}