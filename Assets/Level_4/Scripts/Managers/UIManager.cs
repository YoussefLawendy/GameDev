using UnityEngine;
using TMPro;
using System.Collections;

namespace Level_4
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance;

        [Header("UI References")]
        [Tooltip("TextMeshPro text for interaction prompts (e.g., 'Press E to Pickup')")]
        [SerializeField] private TextMeshProUGUI interactionPromptText;
        
        [Tooltip("TextMeshPro text for tutorial messages")]
        [SerializeField] private TextMeshProUGUI tutorialMessageText;
        
        [Header("Settings")]
        [Tooltip("How long tutorial messages stay visible (in seconds)")]
        [SerializeField] private float tutorialMessageDuration = 3f;

        private Coroutine _tutorialMessageCoroutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            
            if (interactionPromptText) interactionPromptText.gameObject.SetActive(false);
            if (tutorialMessageText) tutorialMessageText.gameObject.SetActive(false);
        }

        public void ShowInteractionPrompt(string message)
        {
            if (interactionPromptText == null) return;
            
            interactionPromptText.text = message;
            interactionPromptText.gameObject.SetActive(true);
        }

        public void HideInteractionPrompt()
        {
            if (interactionPromptText == null) return;
            
            interactionPromptText.gameObject.SetActive(false);
        }

        public void ShowTutorialMessage(string message, float duration = 5f)
        {
            if (tutorialMessageText == null) return;
            
            if (_tutorialMessageCoroutine != null)
            {
                StopCoroutine(_tutorialMessageCoroutine);
            }
            
            if (duration < 0)
            {
                duration = tutorialMessageDuration;
            }
            
            _tutorialMessageCoroutine = StartCoroutine(ShowTutorialMessageCoroutine(message, duration));
        }

        private IEnumerator ShowTutorialMessageCoroutine(string message, float duration)
        {
            tutorialMessageText.text = message;
            tutorialMessageText.gameObject.SetActive(true);
            
            yield return new WaitForSeconds(duration);
            
            tutorialMessageText.gameObject.SetActive(false);
            _tutorialMessageCoroutine = null;
        }

        /// <summary>
        /// Hides the tutorial message immediately
        /// </summary>
        public void HideTutorialMessage()
        {
            if (tutorialMessageText == null) return;
            
            if (_tutorialMessageCoroutine != null)
            {
                StopCoroutine(_tutorialMessageCoroutine);
                _tutorialMessageCoroutine = null;
            }
            
            tutorialMessageText.gameObject.SetActive(false);
        }
    }
}
