using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace Level_4
{
    public class FlashbackEffect : MonoBehaviour
    {
        public static FlashbackEffect Instance;
        
        [Header("UI References")]
        [Tooltip("The White Image that fills the screen")]
        [SerializeField] private Image whiteScreen;
        
        [Header("Settings")]
        [SerializeField] private float fadeDuration = 1.0f;
        
        [Header("Audio")]
        [SerializeField] private AudioClip flashbackSound; 

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (whiteScreen != null)
            {
                whiteScreen.canvasRenderer.SetAlpha(0f);
                whiteScreen.gameObject.SetActive(true); 
            }
        }

        public void TriggerFlashback()
        {
            StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            if(AudioManager.Instance != null && flashbackSound != null)
            {
                AudioManager.Instance.PlayOneShot(flashbackSound);
            }

            if (whiteScreen)
            {
                whiteScreen.canvasRenderer.SetAlpha(0f);
                whiteScreen.CrossFadeAlpha(1f, 0.05f, false);
            }
            
            yield return new WaitForSeconds(0.05f);
            
            if (whiteScreen)
            {
                whiteScreen.CrossFadeAlpha(0f, fadeDuration, false);
            }
        }
    }
}