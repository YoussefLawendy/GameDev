using UnityEngine;

namespace Level_4
{
    public class MemoryItem : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        public string memoryID;
        
        [Header("Visuals")]
        [SerializeField] private GameObject visualMesh;
        [SerializeField] private ParticleSystem collectParticles;

        [Header("Special Effects")]
        [Tooltip("Check this ONLY for the Pocketwatch")]
        [SerializeField] private bool unlocksTimeTravel = false;
        
        [Tooltip("Message to show after collecting (e.g., tutorial for time travel)")]
        [SerializeField] private string customTutorialMessage = ""; 
        [SerializeField] private float messageDuration = 5f;

        private bool _isCollected = false;

        private void Start()
        {
            
        }

        public string GetInteractionPrompt()
        {
            return $"Press E to Remember {memoryID}";
        }

        public void OnInteract()
        {
            if (_isCollected) return;

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.CollectMemory(memoryID);
            }
            
            if (unlocksTimeTravel)
            {
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.UnlockTimeTravel();
                }
                
                if (UIManager.Instance != null && !string.IsNullOrEmpty(customTutorialMessage))
                {
                    UIManager.Instance.ShowTutorialMessage(customTutorialMessage, messageDuration);
                }
            }
            
            if (FlashbackEffect.Instance != null) 
            {
                FlashbackEffect.Instance.TriggerFlashback();
            }
            
            if (collectParticles != null) 
            {
                collectParticles.Play();
            }
            
            DisableVisuals();
            _isCollected = true;
        }

        public void CheckExistence()
        {
            if (PlayerPrefs.GetInt("Level4_Memory_" + memoryID) == 1)
            {
                _isCollected = true;
                DisableVisuals();
                
                if (unlocksTimeTravel && TimeManager.Instance != null)
                {
                    TimeManager.Instance.UnlockTimeTravel();
                }
            }
        }

        private void DisableVisuals()
        {
            if(visualMesh) visualMesh.SetActive(false);
            GetComponent<Collider>().enabled = false;
        }
    }
}