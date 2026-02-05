using UnityEngine;

namespace Level_1
{
    public class DestroyObstacles : MonoBehaviour
    {
    
    void Start()
    {
        
    }

    // Update is called once per frame
    private void OnTriggerExit(Collider other)
    {
        Destroy(other.gameObject);
    }
    }
}
