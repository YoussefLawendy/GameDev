using UnityEngine;
using TMPro;

public class Speedometer : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The car's Rigidbody to read velocity from")]
    [SerializeField] private Rigidbody carRigidbody;
    
    [Tooltip("The needle RectTransform to rotate")]
    [SerializeField] private RectTransform needleTransform;
    
    [Tooltip("TMP Text to display speed value")]
    [SerializeField] private TMP_Text speedText;

    [Header("Speed Settings")]
    [Tooltip("Minimum speed on the gauge")]
    [SerializeField] private float minSpeed = 20f;
    
    [Tooltip("Maximum speed on the gauge")]
    [SerializeField] private float maxSpeed = 300f;
    
    [Tooltip("Speed unit multiplier (3.6 converts m/s to km/h)")]
    [SerializeField] private float speedMultiplier = 3.6f;

    [Header("Needle Rotation")]
    [Tooltip("Needle rotation angle at minimum speed")]
    [SerializeField] private float minAngle = 130f;
    
    [Tooltip("Needle rotation angle at maximum speed")]
    [SerializeField] private float maxAngle = -130f;
    
    [Tooltip("How fast the needle moves (higher = smoother but slower)")]
    [SerializeField] private float needleSmoothSpeed = 10f;

    private float currentNeedleAngle;

    void Start()
    {
        currentNeedleAngle = minAngle;
        if (needleTransform != null)
            needleTransform.localRotation = Quaternion.Euler(0f, 0f, currentNeedleAngle);
    }

    void Update()
    {
        if (carRigidbody == null) return;

        float speed = carRigidbody.linearVelocity.magnitude * speedMultiplier;
        
        float clampedSpeed = Mathf.Clamp(speed, minSpeed, maxSpeed);
        float speedPercent = (clampedSpeed - minSpeed) / (maxSpeed - minSpeed);
        float targetAngle = Mathf.Lerp(minAngle, maxAngle, speedPercent);
        
        currentNeedleAngle = Mathf.Lerp(currentNeedleAngle, targetAngle, Time.deltaTime * needleSmoothSpeed);
        
        if (needleTransform != null)
            needleTransform.localRotation = Quaternion.Euler(0f, 0f, currentNeedleAngle);
        
        if (speedText != null)
            speedText.text = Mathf.RoundToInt(speed).ToString();
    }
}
