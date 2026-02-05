using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    private float health;
    private float lerpTimer;

    [Header("Health Bar")]
    public float maxHealth = 100f;
    public float chipSpeed = 2f;
    public Image frontHealthBar;
    public Image backHealthBar;

    [Header("Damage Overlay")]
    public Image overlay;
    public float duration;
    public float fadeSpeed;

    private float durationTimer;
    private bool isDead;

    private CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Start()
    {
        health = maxHealth;   // 🔴 IMPORTANT
        lerpTimer = 0f;

        
        if (!PlayerPrefs.HasKey("PlayerX"))
        {
            SaveCheckpoint();
        }

        LoadCheckpoint();

        frontHealthBar.fillAmount = 1f;
        backHealthBar.fillAmount = 1f;
        overlay.color = new Color(overlay.color.r, overlay.color.g, overlay.color.b, 0);
    }

    void Update()
    {
        health = Mathf.Clamp(health, 0, maxHealth);
        UpdateHealthUI();

        
        if (health <= 0 && !isDead)
        {
            Die();
        }

        
        if (overlay.color.a > 0f)
        {
            if (health < 30f)
                return;

            durationTimer += Time.deltaTime;
            if (durationTimer > duration)
            {
                float tempAlpha = overlay.color.a;
                tempAlpha -= fadeSpeed * Time.deltaTime;
                overlay.color = new Color(
                    overlay.color.r,
                    overlay.color.g,
                    overlay.color.b,
                    tempAlpha
                );
            }
        }
    }

    // ================= DAMAGE / HEAL =================

    public void TakeDamage(float damage)
    {
        health -= damage;
        lerpTimer = 0f;
        durationTimer = 0f;
        overlay.color = new Color(overlay.color.r, overlay.color.g, overlay.color.b, 0.7f);
    }

    public void Heal(float healAmount)
    {
        health += healAmount;
        lerpTimer = 0f;
    }

    // ================= DEATH / RESPAWN =================

    void Die()
    {
        isDead = true;
        Respawn();
    }

    void Respawn()
    {
        Vector3 respawnPos = GetCheckpointPosition();

        if (controller != null)
            controller.enabled = false;

        transform.position = respawnPos;

        if (controller != null)
            controller.enabled = true;

        health = maxHealth;
        isDead = false;
    }

    // ================= CHECKPOINT =================

    public void SaveCheckpoint()
    {
        PlayerPrefs.SetFloat("PlayerX", transform.position.x);
        PlayerPrefs.SetFloat("PlayerY", transform.position.y);
        PlayerPrefs.SetFloat("PlayerZ", transform.position.z);
        PlayerPrefs.Save();
    }

    void LoadCheckpoint()
    {
        if (!PlayerPrefs.HasKey("PlayerX"))
        {
            health = maxHealth;
            return;
        }

        Vector3 savedPos = GetCheckpointPosition();

        if (controller != null)
            controller.enabled = false;

        transform.position = savedPos;

        if (controller != null)
            controller.enabled = true;

        health = maxHealth;
    }

    Vector3 GetCheckpointPosition()
    {
        return new Vector3(
            PlayerPrefs.GetFloat("PlayerX"),
            PlayerPrefs.GetFloat("PlayerY"),
            PlayerPrefs.GetFloat("PlayerZ")
        );
    }

    // ================= UI =================

    // void UpdateHealthUI()
    // {
    //     float fillF = frontHealthBar.fillAmount;
    //     float fillB = backHealthBar.fillAmount;
    //     float hFraction = health / maxHealth;

    //     if (fillB > hFraction)
    //     {
    //         frontHealthBar.fillAmount = hFraction;
    //         backHealthBar.color = Color.red;
    //         lerpTimer += Time.deltaTime;
    //         float percent = lerpTimer / chipSpeed;
    //         percent *= percent;
    //         backHealthBar.fillAmount = Mathf.Lerp(fillB, hFraction, percent);
    //     }

    //     if (fillF < hFraction)
    //     {
    //         backHealthBar.color = Color.green;
    //         backHealthBar.fillAmount = hFraction;
    //         lerpTimer += Time.deltaTime;
    //         float percent = lerpTimer / chipSpeed;
    //         percent *= percent;
    //         frontHealthBar.fillAmount = Mathf.Lerp(fillF, hFraction, percent);
    //     }
    // }

    void UpdateHealthUI()
{
    float hFraction = health / maxHealth;

    // Damage
    if (backHealthBar.fillAmount > hFraction)
    {
        frontHealthBar.fillAmount = hFraction;
        backHealthBar.color = Color.red;

        lerpTimer += Time.deltaTime;
        float percent = Mathf.Clamp01(lerpTimer / chipSpeed);
        percent *= percent;

        backHealthBar.fillAmount =
            Mathf.Lerp(backHealthBar.fillAmount, hFraction, percent);
    }
    // Heal
    else if (frontHealthBar.fillAmount < hFraction)
    {
        backHealthBar.color = Color.green;
        backHealthBar.fillAmount = hFraction;

        lerpTimer += Time.deltaTime;
        float percent = Mathf.Clamp01(lerpTimer / chipSpeed);
        percent *= percent;

        frontHealthBar.fillAmount =
            Mathf.Lerp(frontHealthBar.fillAmount, hFraction, percent);
    }
}

}
