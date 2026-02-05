using TMPro;
using UnityEngine;

namespace Level_1
{
    public class GameManager : MonoBehaviour
    {
    public static GameManager Instance;

    int coinScore = 0;
    [SerializeField] TextMeshProUGUI coinText;
    [SerializeField] float widthPerDigit = 35f;
    [SerializeField] RectTransform panel;

    int lastDigitCount = 1;

    [SerializeField] GameObject UI;
    public static bool IsPaused;


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!IsPaused)
                Pause();
            else
                Resume();
        }
    }
    private void Awake()
    {
        Instance = this;
    }
    public void Resume()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (UI != null)
            UI.SetActive(false);
        IsPaused = false;
    }
    public void Pause()
    {
        if (UI != null)
            UI.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;
        IsPaused = true;
    }
    public void AddCoin(int amount)
    {
        coinScore += amount;
        coinText.text = coinScore.ToString();
        UpdatePanelWidth();
    }

    void UpdatePanelWidth()
    {
        int digitCount = coinScore.ToString().Length;

        if (digitCount > lastDigitCount)
        {
            int diff = digitCount - lastDigitCount;
            panel.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                panel.rect.width + diff * widthPerDigit
            );

            lastDigitCount = digitCount;
        }
    }

   
    }
}
