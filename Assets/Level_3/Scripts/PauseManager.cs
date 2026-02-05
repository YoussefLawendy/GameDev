using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using EasyTransition;
using Level_4;
public class PauseManager : MonoBehaviour
{
    [SerializeField]
    private TransitionSettings transitionSettings;
    [SerializeField]
    private int delay;
    [Header("References")]
    [Tooltip("UI panel to show when paused")]
    [SerializeField] private GameObject pausePanel;

    [Tooltip("Input action reference to toggle pause (e.g., Escape or Start)")]
    [SerializeField] private InputActionReference pauseAction;

    [Tooltip("Name of the main menu scene to load for BackToMainMenu")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Tooltip("Optional: whether to show the cursor when paused")]
    [SerializeField] private bool showCursorOnPause = true;

    private bool isPaused = false;

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    void OnEnable()
    {
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.Enable();
            pauseAction.action.performed += OnPausePerformed;
        }
    }

    void OnDisable()
    {
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.performed -= OnPausePerformed;
            pauseAction.action.Disable();
        }
    }

    void OnPausePerformed(InputAction.CallbackContext ctx)
    {
        TogglePause();
    }

    public void TogglePause()
    {
        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        if (pausePanel != null)
            pausePanel.SetActive(isPaused);

        Time.timeScale = isPaused ? 0f : 1f;

        if (showCursorOnPause)
        {
            Cursor.visible = isPaused;
            Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }

    // Hook these methods to your UI buttons
    public void Resume()
    {
        SetPaused(false);
    }

    public void RestartLevel()
    {
        // Clear saved checkpoint for this level if DeliveryManager exists
        if (DeliveryManager.Instance != null)
        {
            DeliveryManager.Instance.ClearSavedCheckpoint();
        }

        if (GameSessionManager.Instance != null)
        {
            GameSessionManager.Instance.ResetGameProgress();
        }

        // Ensure timeScale restored before reload
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMainMenu()
    {
        Time.timeScale = 1f;
        TransitionManager.Instance().Transition(0, transitionSettings, delay);
    }
}
