using UnityEngine;

public class CheckpointInteractable : Interactable
{
    protected override void Interact()
    {
        PlayerStats playerStats = FindObjectOfType<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.SavePlayer();
            Debug.Log("Checkpoint Saved");
        }
    }
}
