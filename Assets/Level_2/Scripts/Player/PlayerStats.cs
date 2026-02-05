using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth;

    private CharacterController characterController;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    void Start()
    {
        LoadPlayer();
    }

    // Called by enemy bullets, traps, etc.
    public void TakeDamage(float damage)
    {
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        currentHealth = 0f;
        Respawn();
    }

    void Respawn()
    {
        Vector3 respawnPosition = GetSavedPosition();

        // Disable controller before teleport (VERY IMPORTANT)
        if (characterController != null)
            characterController.enabled = false;

        transform.position = respawnPosition;

        if (characterController != null)
            characterController.enabled = true;

        currentHealth = maxHealth;
    }

    // ================= SAVE / LOAD =================

    public void SavePlayer()
    {
        PlayerPrefs.SetFloat("PlayerX", transform.position.x);
        PlayerPrefs.SetFloat("PlayerY", transform.position.y);
        PlayerPrefs.SetFloat("PlayerZ", transform.position.z);
        PlayerPrefs.SetFloat("PlayerHealth", currentHealth);
        PlayerPrefs.Save();
    }

    public void LoadPlayer()
    {
        if (!PlayerPrefs.HasKey("PlayerX"))
        {
            currentHealth = maxHealth;
            return;
        }

        Vector3 savedPosition = GetSavedPosition();

        if (characterController != null)
            characterController.enabled = false;

        transform.position = savedPosition;

        if (characterController != null)
            characterController.enabled = true;

        currentHealth = PlayerPrefs.GetFloat("PlayerHealth", maxHealth);
    }

    Vector3 GetSavedPosition()
    {
        return new Vector3(
            PlayerPrefs.GetFloat("PlayerX"),
            PlayerPrefs.GetFloat("PlayerY"),
            PlayerPrefs.GetFloat("PlayerZ")
        );
    }
}
