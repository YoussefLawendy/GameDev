using UnityEngine;

namespace Level_4
{
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance;

        [Header("World Roots")]
        [Tooltip("Parent object containing all Present-day objects (Ruins)")]
        [SerializeField] private GameObject PresentRoot;
        
        [Tooltip("Parent object containing all Past-day objects (Clean/Memories)")]
        [SerializeField] private GameObject PastRoot;

        [Header("References")]
        [Tooltip("Drag the GameObject with the StarterAssetsInputs script here (usually the Player)")]
        [SerializeField] private StarterAssetsInputs playerInput;
        
        [Tooltip("Drag the object with the ObraDinnFeatureToggler script here")]
        [SerializeField] private ObraDinnFeatureToggler visualToggler;
        
        [Header("SFX")]
        [SerializeField] private AudioClip switchToPastSFX;
        [SerializeField] private AudioClip switchToPresentSFX;
        
        
        [Header("Music")]
        [SerializeField] private AudioClip presentMusic;
        [SerializeField] private AudioClip pastMusic;
        
        public bool IsInPast { get; private set; } = false;
        
        private bool _isSwitchBlocked = false;
        private bool _isTimeTravelUnlocked = false; 
        private const string RequiredItemID = "pocketwatch";

        public Transform CurrentTimeRoot => IsInPast ? PastRoot.transform : PresentRoot.transform;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            if (playerInput == null) playerInput = FindFirstObjectByType<StarterAssetsInputs>();
            if (visualToggler == null) visualToggler = FindFirstObjectByType<ObraDinnFeatureToggler>();
            
            IsInPast = false;
            UpdateWorldState();
        }
        

        public void AttemptSwitch()
        {
            if (_isSwitchBlocked) return;
    
            if (!_isTimeTravelUnlocked)
            {
                Debug.Log("You need to find the Pocketwatch first.");
                return;
            }

            IsInPast = !IsInPast;
            UpdateWorldState();
        }

        private void UpdateWorldState()
        {
            if(PresentRoot) PresentRoot.SetActive(!IsInPast);
            if(PastRoot) PastRoot.SetActive(IsInPast);

            if (visualToggler)
            {
                visualToggler.SetFeatureActive(IsInPast);
            }
            if(AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot(IsInPast ? switchToPastSFX : switchToPresentSFX);
            }
        }

        public void SetSwitchBlocked(bool isBlocked)
        {
            _isSwitchBlocked = isBlocked;
        }
        
        public void UnlockTimeTravel()
        {
            _isTimeTravelUnlocked = true;
            Debug.Log("Time Travel Ability Unlocked");
        }
    }
}