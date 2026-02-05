using UnityEngine;

public class Bullet : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        Transform hitTransform = collision.transform;

        if (hitTransform.CompareTag("Player"))
        {
            PlayerHealth health = hitTransform.GetComponent<PlayerHealth>();
            if (health != null)
            {
                health.TakeDamage(10);
            }
        }

        Destroy(gameObject);
    }
}
