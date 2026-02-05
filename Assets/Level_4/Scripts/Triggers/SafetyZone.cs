using UnityEngine;

namespace Level_4
{
    public class SafetyZone : MonoBehaviour
    {
        [Tooltip("If true, the player cannot switch time while inside this trigger.")]
        [SerializeField] private bool blockSwitching = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.SetSwitchBlocked(blockSwitching);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.SetSwitchBlocked(!blockSwitching);
                }
            }
        }
    }
}