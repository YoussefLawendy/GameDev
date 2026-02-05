using UnityEngine;

namespace Level_4
{
    public class CheckpointTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                GameSessionManager.Instance.SavePosition(other.transform.position);
                Debug.Log("Checkpoint Reached & Saved");
                
                gameObject.SetActive(false); 
            }
        }
    }
}