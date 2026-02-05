using UnityEngine;

namespace Level_1
{
    public class ChaserMovement : MonoBehaviour
    {
    public Transform player;
    public float zStopOffset = 0.5f;

    Vector3 lastPlayerPos;
    bool stopped;

    void Start()
    {
        lastPlayerPos = player.position;
    }

    void Update()
    {
        if (stopped) return;

        Vector3 playerDelta = player.position - lastPlayerPos;

        // Copy movement
        transform.position += playerDelta;

        // Stop before reaching player on Z
        float maxZ = player.position.z - zStopOffset;
        if (transform.position.z >= maxZ)
        {
            Vector3 pos = transform.position;
            pos.z = maxZ;
            transform.position = pos;
            stopped = true;
        }

        lastPlayerPos = player.position;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Player"))
        {
            stopped = true;
        }
    }
    }
}
