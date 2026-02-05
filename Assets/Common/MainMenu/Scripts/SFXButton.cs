using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SFXButton : MonoBehaviour
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public bool playOnStart = false; // optional: play once when scene opens

    Button btn;

    void Awake()
    {
        btn = GetComponent<Button>();
    }

    void Start()
    {
        // safe runtime binding to the persistent AudioManager
        if (btn != null)
            btn.onClick.AddListener(OnClickPlaySfx);

        if (playOnStart && clip != null)
            Play();
    }

    void OnDestroy()
    {
        if (btn != null)
            btn.onClick.RemoveListener(OnClickPlaySfx);
    }

    void OnClickPlaySfx()
    {
        Play();
    }

    public void Play()
    {
        if (AudioManager.Instance == null) return;
        // Use the AudioManager's public play method (adjust name to match your class)
        AudioManager.Instance.PlayOneShot(clip, volume);
    }
}
