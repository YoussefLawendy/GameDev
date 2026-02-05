using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Attach this to a GameObject in your Main Menu scene. It will bind the scene's
/// UI controls (sliders, mute button/image, sprites) to the persistent AudioManager singleton.
/// It also cleans up the AudioManager references when the UI object is disabled/destroyed so
/// the AudioManager won't hold references to destroyed scene objects.
/// </summary>
public class AudioMenuBinder : MonoBehaviour
{
    [Header("UI Elements (assign in inspector)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    public Button muteButton;
    public Image muteImage;
    public Sprite spriteMuted;
    public Sprite spriteUnmuted;

    void Start()
    {
        // Initial bind on Start
        Bind();

        // Re-bind if a new scene is loaded while this GameObject is still present
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        CleanupBindings();
    }

    void OnDisable()
    {
        // If the UI is disabled (scene change / unloading), remove references from AudioManager
        CleanupBindings();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Re-bind in case UI was recreated or values need refreshing
        Bind();
    }

    void Bind()
    {
        var am = AudioManager.Instance;
        if (am == null)
        {
            Debug.LogWarning("AudioMenuBinder: No AudioManager instance present to bind to.");
            return;
        }

        // Assign UI references into the singleton so other systems (and the singleton itself) can keep using them
        am.masterSlider = masterSlider;
        am.musicSlider = musicSlider;
        am.sfxSlider = sfxSlider;
        am.muteImage = muteImage;
        am.spriteMuted = spriteMuted;
        am.spriteUnmuted = spriteUnmuted;

        // Wire slider callbacks directly to the AudioManager methods (safe even if AudioManager also wires them)
        if (masterSlider != null)
        {
            masterSlider.onValueChanged.RemoveAllListeners();
            masterSlider.value = PlayerPrefs.GetFloat("master_volume", 1f);
            masterSlider.onValueChanged.AddListener(am.SetMasterVolume);
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.value = PlayerPrefs.GetFloat("music_volume", 1f);
            musicSlider.onValueChanged.AddListener(am.SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.value = PlayerPrefs.GetFloat("sfx_volume", 1f);
            sfxSlider.onValueChanged.AddListener(am.SetSFXVolume);
        }

        if (muteButton != null)
        {
            muteButton.onClick.RemoveAllListeners();
            muteButton.onClick.AddListener(am.ToggleMute);
        }

        // Ensure audio sources and listener match saved values in case AudioManager started earlier
        am.RefreshUIBindings();
    }

    void CleanupBindings()
    {
        var am = AudioManager.Instance;
        if (am == null) return;

        // Only clear the singleton references if they point to the UI this script provided.
        if (am.masterSlider == masterSlider) am.masterSlider = null;
        if (am.musicSlider == musicSlider) am.musicSlider = null;
        if (am.sfxSlider == sfxSlider) am.sfxSlider = null;
        if (am.muteImage == muteImage) am.muteImage = null;

        // Also remove listeners we added so we don't leak callbacks to destroyed objects.
        if (masterSlider != null) masterSlider.onValueChanged.RemoveAllListeners();
        if (musicSlider != null) musicSlider.onValueChanged.RemoveAllListeners();
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveAllListeners();
        if (muteButton != null) muteButton.onClick.RemoveAllListeners();
    }
}
