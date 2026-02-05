using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance;

    [Header("Scene refs")]
    [SerializeField] private Transform pickPointsParent;      // parent with N children (positions)
    [SerializeField] private Transform parkingPointsParent;   // parent with N children (positions) OR contains existing parking objects
    [SerializeField] private GameObject boxPrefab;            // prefab for pickup box
    [Tooltip("Optional: if set, this prefab will be instantiated at each child of parkingPointsParent.")]
    [SerializeField] private GameObject parkingPrefab;        // optional: if null, existing children under parkingPointsParent will be used
    [Tooltip("Reference to the car transform for checkpoint saving/restoring")]
    [SerializeField] private Transform carTransform;

    [Header("Gameplay")]
    [SerializeField] private int total = 3;
    [Tooltip("For quick testing: spawn only one pickup and one parking on Start")]
    [SerializeField] private bool spawnSingleOnStart = false;
    
    [Header("Final Destination")]
    [Tooltip("The final point player must reach after completing all deliveries")]
    [SerializeField] private Transform finalDestination;
    [Tooltip("Optional: prefab to spawn at final destination (like a goal marker)")]
    [SerializeField] private GameObject finalDestinationPrefab;
    [Tooltip("Distance threshold to consider player has reached the final destination")]
    [SerializeField] private float finalDestinationRadius = 5f;

    [Header("Timer & Checkpoint System")]
    [Tooltip("Enable the timer + checkpoint system")]
    [SerializeField] private bool enableTimerSystem = true;
    [Tooltip("For testing: use a short 10s timer instead of 5 minutes")]
    [SerializeField] private bool useTestTimer = false;
    [Tooltip("Time limit per action (pickup or delivery) in seconds. Default 5 minutes.")]
    [SerializeField] private float timeLimitSeconds = 300f;
    [Tooltip("Short timer for testing (seconds)")]
    [SerializeField] private float testTimeLimitSeconds = 10f;

    [Tooltip("If true, any saved checkpoint in PlayerPrefs will be cleared when the scene starts (useful for testing)")]
    [SerializeField] private bool clearSavedOnStart = false;

    [Header("UI")]
    [Tooltip("Optional: UI Text to display the current pickup/delivery timer")]
    [SerializeField] private TMP_Text timerText;
    
    [Tooltip("UI Text to display current phase (Pickup/Delivery)")]
    [SerializeField] private TMP_Text phaseText;
    
    [Tooltip("Optional: parent GameObject (Image) that contains the timerText; will be enabled/disabled automatically")]
    [SerializeField] private GameObject timerParent;
    [Tooltip("Optional: parent GameObject (Image) that contains the phaseText; will be enabled/disabled automatically")]
    [SerializeField] private GameObject phaseParent;
    [Header("Lore Intro")]
    [SerializeField]
    private GameObject loreParent;
    
    [Tooltip("UI Text to display intro lore with typewriter effect")]
    [SerializeField] private TMP_Text loreText;
    
    [Tooltip("Time between each character typed (seconds)")]
    [SerializeField] private float typewriterSpeed = 0.03f;
    
    [Tooltip("Pause time between lines (seconds)")]
    [SerializeField] private float linePauseTime = 0.8f;
    
    [Tooltip("Skip lore intro (for testing)")]
    [SerializeField] private bool skipLore = false;

    [Header("Mini-Map")]
    [Tooltip("Optional: MiniMapPathRenderer to update path display on target changes")]
    [SerializeField] private MiniMapPathRenderer miniMapPathRenderer;

    private List<PickupBox> boxes = new List<PickupBox>();
    private List<ParkingArea> parkings = new List<ParkingArea>();

    private int currentIndex = 0;

    public enum Phase { Pickup, Delivery, FinalDestination, Complete }
    public Phase phase = Phase.Pickup;
    
    // Final destination
    private GameObject finalDestinationInstance;
    private bool reachedFinalDestination = false;

    // Timer
    private float timer = 0f;
    private bool timerRunning = false;

    // Checkpoint state (serializable for JSON storage)
    [System.Serializable]
    public class Checkpoint
    {
        public Phase phase;
        public int index;
        public Vector3 carPosition;
        public Quaternion carRotation;
        public List<bool> boxesActive; // which boxes were active/exist
        public bool reachedFinal; // whether final destination was reached
    }
    private Checkpoint lastCheckpoint;

    // PlayerPrefs key (we store the whole checkpoint as JSON)
    private const string PREF_CHECKPOINT_JSON = "DeliveryCheckpoint_Data";

    // Lore state
    private bool loreFinished = false;
    private bool deliveryStarted = false;

    // Lore text lines
    private readonly string[] loreLines = new string[]
    {
        "At 33, life seemed ordinary…",
        "routines, schedules, endless waiting.",
        "",
        "But some dreams refuse to stay quiet.",
        "",
        "Years of planning, saving, and patience…",
        "finally, the keys were his.",
        "",
        "The Agera R.",
        "Not just a car.",
        "A machine built for speed… and daring.",
        "",
        "In his 30s, he stopped playing safe.",
        "The city streets became a challenge,",
        "each turn a test of skill,",
        "each tight corner a measure of courage.",
        "",
        "The clock was always ticking.",
        "Precision mattered. Timing mattered.",
        "Control mattered.",
        "",
        "With every run, he pushed limits,",
        "testing his car… testing himself.",
        "",
        "Dreams don't care about age.",
        "Risk does.",
        "Thrill does.",
        "Mastery does.",
        "",
        "The city is his course.",
        "The Agera R is his tool.",
        "The thrill… is his reward."
    };

    void Awake()
    {
        Instance = this;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    void Start()
    {
        if (spawnSingleOnStart) total = 1;
        total = Mathf.Min(total, Mathf.Min(pickPointsParent.childCount, parkingPointsParent.childCount));

        // Hide phase and timer UI (parents) initially until delivery gameplay starts
        if (phaseText != null) phaseText.text = "";
        if (loreText != null) loreText.text = "";
        if (phaseParent != null) phaseParent.SetActive(false);
        else if (phaseText != null && phaseText.transform.parent != null) phaseText.transform.parent.gameObject.SetActive(false);

        if (timerParent != null) timerParent.SetActive(false);
        else if (timerText != null && timerText.transform.parent != null) timerText.transform.parent.gameObject.SetActive(false);

        // Disable mini-map path renderer until gameplay starts
        if (miniMapPathRenderer != null)
            miniMapPathRenderer.gameObject.SetActive(false);

        // Hide final destination until all deliveries are complete
        if (finalDestination != null)
            finalDestination.gameObject.SetActive(false);

        // Optionally clear saved data on start (useful for testing)
        if (clearSavedOnStart)
        {
            ClearSavedCheckpoint();
            Debug.Log("Cleared saved checkpoint on start (clearSavedOnStart=true)");
        }

        // Try to load saved checkpoint from PlayerPrefs
        if (LoadCheckpointFromPrefs())
        {
            Debug.Log("Loaded saved checkpoint from PlayerPrefs");
            LoadCheckpoint();
            // Skip lore if resuming from checkpoint
            loreFinished = true;
            StartDeliveryGameplay();
        }
        else
        {
            // Start with lore intro
            if (skipLore)
            {
                loreFinished = true;
                StartDeliveryGameplay();
            }
            else
            {
                StartCoroutine(PlayLoreIntro());
            }
        }
    }

    IEnumerator PlayLoreIntro()
    {
        if (loreText == null)
        {
            loreFinished = true;
            StartDeliveryGameplay();
            yield break;
        }

        // Enable lore parent so text is visible
        if (loreParent != null)
            loreParent.SetActive(true);

        loreText.text = "";
        string fullText = "";

        foreach (string line in loreLines)
        {
            // Type each character
            foreach (char c in line)
            {
                fullText += c;
                loreText.text = fullText;
                yield return new WaitForSeconds(typewriterSpeed);
            }

            // Add newline and pause between lines
            fullText += "\n";
            loreText.text = fullText;
            yield return new WaitForSeconds(linePauseTime);
        }

        // Wait a moment after lore finishes
        yield return new WaitForSeconds(2f);

        // Fade out or clear lore text
        loreText.text = "";
        // hide lore parent (if any)
        if (loreParent != null)
            loreParent.SetActive(false);
        loreFinished = true;

        // Start the delivery gameplay
        StartDeliveryGameplay();
    }

    void StartDeliveryGameplay()
    {
        if (deliveryStarted) return;
        deliveryStarted = true;

        // Spawn boxes and parkings now that lore finished
        SpawnBoxesAtPickPoints();
        RegisterParkingAreas();

        RefreshActiveTargets();
        UpdatePhaseText();
        SaveCheckpoint();
        StartTimer();
        // Enable UI panels and mini-map when gameplay starts
        if (phaseParent != null) phaseParent.SetActive(true);
        else if (phaseText != null && phaseText.transform.parent != null) phaseText.transform.parent.gameObject.SetActive(true);

        // Only show timer UI when timer system is enabled
        if (enableTimerSystem)
        {
            if (timerParent != null) timerParent.SetActive(true);
            else if (timerText != null && timerText.transform.parent != null) timerText.transform.parent.gameObject.SetActive(true);
        }

        if (miniMapPathRenderer != null)
            miniMapPathRenderer.gameObject.SetActive(true);
        Debug.Log("Delivery gameplay started!");
    }

    void Update()
    {
        // Check if player reached final destination
        if (phase == Phase.FinalDestination)
        {
            CheckFinalDestination();
        }

        if (!enableTimerSystem || !timerRunning) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            OnTimerExpired();
        }
        // update UI text if assigned
        if (timerText != null)
        {
            timerText.text = GetRemainingTimeFormatted();
        }
    }

    void StartTimer()
    {
        if (!enableTimerSystem) return;
        timer = useTestTimer ? testTimeLimitSeconds : timeLimitSeconds;
        timerRunning = true;
        Debug.Log($"Timer started: {timer}s");
        if (timerText != null)
        {
            timerText.text = GetRemainingTimeFormatted();
        }
    }

    void StopTimer()
    {
        timerRunning = false;
        if (timerText != null)
        {
            timerText.text = "";
        }
    }

    void UpdatePhaseText()
    {
        if (phaseText == null) return;
        
        if (phase == Phase.Pickup)
        {
            phaseText.text = $"PICKUP {currentIndex + 1}/{total}";
        }
        else if (phase == Phase.Delivery)
        {
            phaseText.text = $"DELIVER {currentIndex + 1}/{total}";
        }
        else if (phase == Phase.FinalDestination)
        {
            phaseText.text = "REACH FINAL DESTINATION";
        }
        else if (phase == Phase.Complete)
        {
            phaseText.text = "LEVEL COMPLETE!";
        }
    }

    void SaveCheckpoint()
    {
        lastCheckpoint = new Checkpoint
        {
            phase = phase,
            index = currentIndex,
            carPosition = carTransform != null ? carTransform.position : Vector3.zero,
            carRotation = carTransform != null ? carTransform.rotation : Quaternion.identity,
            boxesActive = new List<bool>(),
            reachedFinal = reachedFinalDestination
        };

        // Save which boxes still exist
        foreach (var box in boxes)
        {
            lastCheckpoint.boxesActive.Add(box != null && box.gameObject.activeSelf);
        }

        // Persist to PlayerPrefs (JSON)
        SaveCheckpointToPrefs();

        Debug.Log($"Checkpoint saved: Phase={phase}, Index={currentIndex}");
    }

    void SaveCheckpointToPrefs()
    {
        // serialize checkpoint to JSON and store under single key
        string json = JsonUtility.ToJson(lastCheckpoint);
        PlayerPrefs.SetString(PREF_CHECKPOINT_JSON, json);
        PlayerPrefs.Save();
    }

    bool LoadCheckpointFromPrefs()
    {
        if (!PlayerPrefs.HasKey(PREF_CHECKPOINT_JSON)) return false;
        string json = PlayerPrefs.GetString(PREF_CHECKPOINT_JSON, "");
        if (string.IsNullOrEmpty(json)) return false;
        try
        {
            lastCheckpoint = JsonUtility.FromJson<Checkpoint>(json);
            // ensure list is non-null
            if (lastCheckpoint.boxesActive == null) lastCheckpoint.boxesActive = new List<bool>();
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Clear saved checkpoint from PlayerPrefs (call on level complete or new game)
    /// </summary>
    public void ClearSavedCheckpoint()
    {
        PlayerPrefs.DeleteKey(PREF_CHECKPOINT_JSON);
        PlayerPrefs.Save();
        Debug.Log("Saved checkpoint cleared from PlayerPrefs");
    }

    [ContextMenu("Clear Saved Checkpoint")]
    void ClearSavedCheckpointMenu()
    {
        ClearSavedCheckpoint();
    }

    void LoadCheckpoint()
    {
        phase = lastCheckpoint.phase;
        currentIndex = lastCheckpoint.index;
        reachedFinalDestination = lastCheckpoint.reachedFinal;

        // Restore car position
        if (carTransform != null)
        {
            carTransform.position = lastCheckpoint.carPosition;
            carTransform.rotation = lastCheckpoint.carRotation;

            // Reset velocity if car has rigidbody
            Rigidbody rb = carTransform.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // Restore boxes that were active at checkpoint
        for (int i = 0; i < boxes.Count && i < lastCheckpoint.boxesActive.Count; i++)
        {
            if (boxes[i] != null)
            {
                boxes[i].gameObject.SetActive(lastCheckpoint.boxesActive[i]);
            }
        }

        RefreshActiveTargets();
        Debug.Log($"Checkpoint loaded: Phase={phase}, Index={currentIndex}");
    }

    void OnTimerExpired()
    {
        StopTimer();
        Debug.Log("Time's up! Reverting to last checkpoint...");
        LoadCheckpoint();
        StartTimer();
    }

    /// <summary>
    /// Get the remaining time in seconds. Useful for UI display.
    /// </summary>
    public float GetRemainingTime() => timer;

    /// <summary>
    /// Get remaining time formatted as MM:SS
    /// </summary>
    public string GetRemainingTimeFormatted()
    {
        int minutes = Mathf.FloorToInt(timer / 60f);
        int seconds = Mathf.FloorToInt(timer % 60f);
        return $"{minutes:00}:{seconds:00}";
    }

    [ContextMenu("Spawn Test Pair")]
    // clears previously spawned children under the point parents and spawns exactly one pair
    public void SpawnTestPair()
    {
        total = 1;
        // destroy previously instantiated children under pick points
        for (int i = 0; i < pickPointsParent.childCount; i++)
        {
            Transform pt = pickPointsParent.GetChild(i);
            DestroyAllChildren(pt);
        }

        // destroy previously instantiated children under parking points
        for (int i = 0; i < parkingPointsParent.childCount; i++)
        {
            Transform pt = parkingPointsParent.GetChild(i);
            DestroyAllChildren(pt);
        }

        SpawnBoxesAtPickPoints();
        RegisterParkingAreas();
        RefreshActiveTargets();
    }

    void DestroyAllChildren(Transform parent)
    {
        // use immediate destroy in editor, normal destroy in play mode
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }
    }

    void SpawnBoxesAtPickPoints()
    {
        boxes.Clear();
        for (int i = 0; i < pickPointsParent.childCount && i < total; i++)
        {
            Transform pt = pickPointsParent.GetChild(i);
            GameObject go = Instantiate(boxPrefab, pt.position, pt.rotation, pt);
            PickupBox pb = go.GetComponent<PickupBox>();
            if (pb == null) pb = go.AddComponent<PickupBox>();
            pb.index = i;
            // parented to the point and reset local transform so it matches exactly
            go.transform.SetParent(pt);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(-90,0,0);
            go.transform.localScale = Vector3.one;

            // ensure collider is trigger
            Collider c = go.GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
            boxes.Add(pb);
        }
    }

    void RegisterParkingAreas()
    {
        parkings.Clear();

        if (parkingPrefab != null)
        {
            for (int i = 0; i < parkingPointsParent.childCount && i < total; i++)
            {
                Transform pt = parkingPointsParent.GetChild(i);
                GameObject go = Instantiate(parkingPrefab, pt.position, pt.rotation, pt);
                ParkingArea pa = go.GetComponent<ParkingArea>();
                if (pa == null) pa = go.AddComponent<ParkingArea>();
                // parented to the point and reset local transform so it matches exactly
                go.transform.SetParent(pt);
                go.transform.localPosition = Vector3.zero;
                // go.transform.localRotation = Quaternion.identity;
                // go.transform.localScale = Vector3.one;
                pa.index = i;
                // ensure parking collider is trigger (we use OnTriggerStay)
                var col = pa.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                parkings.Add(pa);
            }
        }
        else
        {
            for (int i = 0; i < parkingPointsParent.childCount && i < total; i++)
            {
                Transform pt = parkingPointsParent.GetChild(i);
                ParkingArea pa = pt.GetComponent<ParkingArea>();
                if (pa == null) pa = pt.gameObject.AddComponent<ParkingArea>();
                pa.index = i;
                var col = pa.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                parkings.Add(pa);
            }
        }
    }

    public bool CanPick(int boxIndex)
    {
        return phase == Phase.Pickup && boxIndex == currentIndex;
    }

    public void OnPicked()
    {
        currentIndex++;

        if (currentIndex >= total)
        {
            phase = Phase.Delivery;
            currentIndex = 0;
            Debug.Log("Pickup complete - Delivery phase started");
        }
        else
        {
            Debug.Log($"Picked. Next pickup: {currentIndex}");
        }

        // Save checkpoint and restart timer after successful pickup
        SaveCheckpoint();
        StartTimer();
        UpdatePhaseText();

        RefreshActiveTargets();
    }

    public bool IsCorrectParking(int parkingIndex)
    {
        return phase == Phase.Delivery && parkingIndex == currentIndex;
    }

    public void TryDeliver(int parkingIndex)
    {
        if (!IsCorrectParking(parkingIndex)) return;

        Debug.Log($"Delivered parking {parkingIndex}");
        currentIndex++;

        if (currentIndex >= total)
        {
            Debug.Log("All deliveries complete! Now reach the final destination.");
            
            // Transition to Final Destination phase
            if (finalDestination != null)
            {
                phase = Phase.FinalDestination;
                ActivateFinalDestination();
                SaveCheckpoint();
                StartTimer();
                UpdatePhaseText();
            }
            else
            {
                // No final destination set, complete immediately
                OnLevelComplete();
            }
        }
        else
        {
            Debug.Log($"Next parking: {currentIndex}");
            // Save checkpoint and restart timer after successful delivery
            SaveCheckpoint();
            StartTimer();
            UpdatePhaseText();
        }

        RefreshActiveTargets();
    }

    void ActivateFinalDestination()
    {
        if (finalDestination == null) return;

        // Spawn final destination marker if prefab is set
        if (finalDestinationPrefab != null && finalDestinationInstance == null)
        {
            finalDestinationInstance = Instantiate(finalDestinationPrefab, finalDestination.position, finalDestination.rotation);
        }
        else if (finalDestination.gameObject != null)
        {
            // Make sure the final destination object is active
            finalDestination.gameObject.SetActive(true);
        }

        Debug.Log("Final destination activated!");
    }

    void CheckFinalDestination()
    {
        if (phase != Phase.FinalDestination) return;
        if (finalDestination == null || carTransform == null) return;

        float distance = Vector3.Distance(carTransform.position, finalDestination.position);
        if (distance <= finalDestinationRadius)
        {
            OnReachedFinalDestination();
        }
    }

    void OnReachedFinalDestination()
    {
        reachedFinalDestination = true;
        Debug.Log("Reached final destination!");
        
        

        OnLevelComplete();
    }

    void OnLevelComplete()
    {
        phase = Phase.Complete;
        StopTimer();
        ClearSavedCheckpoint(); // Clear saved data on level complete
        UpdatePhaseText();
        Debug.Log("LEVEL COMPLETE!");
        
        // Hide mini-map path
        if (miniMapPathRenderer != null)
            miniMapPathRenderer.gameObject.SetActive(false);
            
    }

    void RefreshActiveTargets()
    {
        for (int i = 0; i < boxes.Count; i++)
        {
            var pb = boxes[i];
            if (pb == null) continue;
            bool isCurrentPickup = (phase == Phase.Pickup && i == currentIndex);
            pb.gameObject.SetActive(isCurrentPickup);
        }

        for (int i = 0; i < parkings.Count; i++)
        {
            var pa = parkings[i];
            if (pa == null) continue;
            bool isCurrentParking = (phase == Phase.Delivery && i == currentIndex);
            bool alreadyDelivered = (phase == Phase.Delivery && i < currentIndex) || (phase == Phase.Pickup) || (phase == Phase.FinalDestination) || (phase == Phase.Complete);
            pa.gameObject.SetActive(isCurrentParking && !alreadyDelivered);
        }

        // Show/hide final destination based on phase
        if (finalDestinationInstance != null)
        {
            finalDestinationInstance.SetActive(phase == Phase.FinalDestination);
        }
        if (finalDestination != null && finalDestinationPrefab == null)
        {
            // If no prefab, toggle the assigned transform directly
            finalDestination.gameObject.SetActive(phase == Phase.FinalDestination);
        }

        if (miniMapPathRenderer != null)
            miniMapPathRenderer.ForceUpdatePath();
    }

    /// <summary>
    /// Get the current target transform (for mini-map or other systems)
    /// </summary>
    public Transform GetCurrentTarget()
    {
        if (phase == Phase.Pickup)
        {
            if (currentIndex < boxes.Count && boxes[currentIndex] != null)
                return boxes[currentIndex].transform;
        }
        else if (phase == Phase.Delivery)
        {
            if (currentIndex < parkings.Count && parkings[currentIndex] != null)
                return parkings[currentIndex].transform;
        }
        else if (phase == Phase.FinalDestination)
        {
            if (finalDestinationInstance != null)
                return finalDestinationInstance.transform;
            return finalDestination;
        }
        return null;
    }

    /// <summary>
    /// Check if the level is complete
    /// </summary>
    public bool IsLevelComplete()
    {
        return phase == Phase.Complete;
    }
}