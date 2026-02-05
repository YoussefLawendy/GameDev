using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using EasyTransition;
namespace Level_1
{
    public class UiHandler : MonoBehaviour
    {
        [SerializeField]
        private TransitionSettings transitionSettings;
        [SerializeField]
        private float delay;
        float sliderValue;
        [SerializeField] TMP_Dropdown dropdown;
        [SerializeField] Toggle toggle;



        private void Start()
        {
            toggle.isOn = false;
        }

        public void Restart()
        {
            GameManager.Instance.Resume();
            AudioManager.Instance.StopBackgroundMusic();
            AudioManager.Instance.PlayMusic();
            SceneManager.LoadScene("Level 1");
        }
        public void ExitGame()
        {
            TransitionManager.Instance().Transition(0, transitionSettings, delay);
        }

        public void ChangeResolution()
        {
            string selectedText = dropdown.options[dropdown.value].text;

            if (selectedText == "1920 * 1080 (FHD)")
            {
                Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
            }
            else if (selectedText == "1280 � 720 (HD)")
            {
                Screen.SetResolution(1280, 720, FullScreenMode.FullScreenWindow);

            }
            else if (selectedText == "2560 � 1440 (2K)")
            {
                Screen.SetResolution(2560, 1440, FullScreenMode.FullScreenWindow);
            }
            else if (selectedText == "3840 � 2160 (4K)")
            {
                Screen.SetResolution(3840, 2160, FullScreenMode.FullScreenWindow);
            }
        }
        public void WindowMode()
        {
            if (toggle.isOn)
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        }
    }
}
