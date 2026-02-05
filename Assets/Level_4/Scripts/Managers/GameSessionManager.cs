using UnityEngine;
using System.Collections.Generic;

namespace Level_4
{
    public class GameSessionManager : MonoBehaviour
    {
        public static GameSessionManager Instance;

        [Header("Settings")]
        [SerializeField] private int totalMemoriesToFind = 5;
        
        [Header("References")]
        [SerializeField] private GameObject robotEndingObject;
        // public GameObject robotThankYouUI; // (Optional, handled by RobotEnding script)

        private HashSet<string> _collectedMemories = new HashSet<string>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            LoadGame();
        }

        public void CollectMemory(string memoryID)
        {
            if (_collectedMemories.Contains(memoryID)) return;
            
            _collectedMemories.Add(memoryID);
            Debug.Log($"Memory Collected: {memoryID}. Total: {_collectedMemories.Count}/{totalMemoriesToFind}");
                
            PlayerPrefs.SetInt("Level4_Memory_" + memoryID, 1);
            SaveProgress();
            CheckEnding();
        }

        public bool HasCollected(string memoryID)
        {
            return _collectedMemories.Contains(memoryID);
        }

        public void SaveProgress()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player)
            {
                Vector3 pos = player.transform.position;
                PlayerPrefs.SetFloat("Level4_SaveX", pos.x);
                PlayerPrefs.SetFloat("Level4_SaveY", pos.y);
                PlayerPrefs.SetFloat("Level4_SaveZ", pos.z);
            }

            int timeState = TimeManager.Instance.IsInPast ? 1 : 0;
            PlayerPrefs.SetInt("Level4_SavedTimeState", timeState);
            
            PlayerPrefs.Save();
            Debug.Log("Game Saved.");
        }
        
        public void SavePosition(Vector3 position)
        {
            PlayerPrefs.SetFloat("Level4_SaveX", position.x);
            PlayerPrefs.SetFloat("Level4_SaveY", position.y);
            PlayerPrefs.SetFloat("Level4_SaveZ", position.z);
            PlayerPrefs.Save();
        }

        private void LoadGame()
        {
            _collectedMemories.Clear();
            
            MemoryItem[] allMemories = FindObjectsByType<MemoryItem>(FindObjectsSortMode.None);

            foreach (var item in allMemories)
            {
                Debug.Log(item.name);
                if (PlayerPrefs.GetInt("Level4_Memory_" + item.memoryID, 0) == 1)
                {
                    _collectedMemories.Add(item.memoryID);
                    item.CheckExistence();
                }
            }

            Debug.Log($"Loaded State: {_collectedMemories.Count}/{totalMemoriesToFind} memories found.");
            
            CheckEnding();

            if (PlayerPrefs.HasKey("Level4_SaveX"))
            {
                Vector3 pos = new Vector3(
                    PlayerPrefs.GetFloat("Level4_SaveX"),
                    PlayerPrefs.GetFloat("Level4_SaveY"),
                    PlayerPrefs.GetFloat("Level4_SaveZ")
                );

                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player)
                {
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if(cc) cc.enabled = false;
                    player.transform.position = pos;
                    if(cc) cc.enabled = true;
                }
            }

            if (PlayerPrefs.HasKey("Level4_SavedTimeState"))
            {
                bool shouldBeInPast = PlayerPrefs.GetInt("Level4_SavedTimeState") == 1;
                
                if (TimeManager.Instance != null && shouldBeInPast != TimeManager.Instance.IsInPast)
                {
                    TimeManager.Instance.SendMessage("AttemptSwitch", SendMessageOptions.DontRequireReceiver);
                }
            }
        }
        
        public void CheckEnding()
        {
            if (_collectedMemories.Count >= totalMemoriesToFind)
            {
                if(robotEndingObject) robotEndingObject.SetActive(true);
            }
            else
            {
                if(robotEndingObject) robotEndingObject.SetActive(false);
            }
        }
        
        [ContextMenu("Clear Save Data")]
        public void ResetGameProgress()
        {
            // PlayerPrefs.DeleteAll();
            PlayerPrefs.DeleteKey("Level4_SaveX");
            PlayerPrefs.DeleteKey("Level4_SaveY");
            PlayerPrefs.DeleteKey("Level4_SaveZ");
            PlayerPrefs.DeleteKey("Level4_SavedTimeState");

            foreach (var memoryID in _collectedMemories)
            {
                PlayerPrefs.DeleteKey("Level4_Memory_" + memoryID);
            }
                
            PlayerPrefs.Save();
    
            _collectedMemories.Clear();
    
            Debug.Log("Save Data Wiped for New Game.");
        }
        
    }
}