using UnityEngine;

public class MuteButton : MonoBehaviour
{
    public void Click()
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.ToggleMute();
    }
}
