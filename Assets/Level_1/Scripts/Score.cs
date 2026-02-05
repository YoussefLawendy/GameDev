using TMPro;
using UnityEngine;

namespace Level_1
{
    public class Score : MonoBehaviour
    {
    public static Score Instance;

    [SerializeField] TextMeshProUGUI scoreText;
    [SerializeField] RectTransform panel;
    [SerializeField] float widthPerDigit = 35f;
    [SerializeField] PlayerMovementRigidbody isGameOver;

    int lastDigitCount = 5;

    int multiplier = 50;

    public float score = 0;


    private void Awake()
    {
        Instance = this;
    }
    
    public float GetScore()
    {
        return score;
    }
    void Start()
    {
        scoreText.text = score.ToString("00000");
    }

    void Update()
    {
        if (!isGameOver.gameEnded)

        {
            score += Time.deltaTime * multiplier;

        scoreText.text = Mathf.FloorToInt(score).ToString("00000");
        UpdatePanelWidth(score);
        }
        
    }

    void UpdatePanelWidth(float score)
    {
        int intScore = Mathf.FloorToInt(score);
        int digitCount = intScore.ToString().Length;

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

    public void MultiplyScoreBy2()
    {
        multiplier *= 2;
    }
    public void ResetMultiplier()
    {
        multiplier = 50; 
    }
    }
}
