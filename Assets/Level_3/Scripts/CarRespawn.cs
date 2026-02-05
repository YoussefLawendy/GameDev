using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class CarRespawn : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The car transform to respawn")]
    [SerializeField] private Transform carTransform;
    
    [Tooltip("The car's Rigidbody")]
    [SerializeField] private Rigidbody carRigidbody;
    
    [Tooltip("Input action to trigger respawn (e.g., R key)")]
    [SerializeField] private InputActionReference respawnAction;

    [Header("Respawn Settings")]
    [Tooltip("Max distance to search for valid NavMesh position")]
    [SerializeField] private float navMeshSearchRadius = 20f;
    
    [Tooltip("Height offset when respawning")]
    [SerializeField] private float respawnHeightOffset = 0.5f;
    
    [Tooltip("Cooldown between respawns (seconds)")]
    [SerializeField] private float respawnCooldown = 2f;

    private float lastRespawnTime = -999f;

    void OnEnable()
    {
        if (respawnAction != null && respawnAction.action != null)
        {
            respawnAction.action.Enable();
            respawnAction.action.performed += OnRespawnPressed;
        }
    }

    void OnDisable()
    {
        if (respawnAction != null && respawnAction.action != null)
        {
            respawnAction.action.performed -= OnRespawnPressed;
        }
    }

    void OnRespawnPressed(InputAction.CallbackContext context)
    {
        TryRespawn();
    }

    public void TryRespawn()
    {
        if (Time.time - lastRespawnTime < respawnCooldown)
        {
            Debug.Log($"Respawn on cooldown. Wait {respawnCooldown - (Time.time - lastRespawnTime):F1}s");
            return;
        }

        if (carTransform == null)
        {
            Debug.LogWarning("CarRespawn: No car transform assigned");
            return;
        }

        Vector3 respawnPos;
        Quaternion respawnRot;

        if (FindNearestNavMeshPosition(carTransform.position, out respawnPos))
        {
            respawnPos.y += respawnHeightOffset;
            respawnRot = GetUprightRotation(carTransform.rotation);
            RespawnCar(respawnPos, respawnRot);
            lastRespawnTime = Time.time;
            Debug.Log($"Car respawned at NavMesh position: {respawnPos}");
        }
        else
        {
            Debug.LogWarning("CarRespawn: Could not find valid NavMesh position nearby");
        }
    }

    bool FindNearestNavMeshPosition(Vector3 origin, out Vector3 result)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(origin, out hit, navMeshSearchRadius, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }
        result = origin;
        return false;
    }

    Quaternion GetUprightRotation(Quaternion currentRotation)
    {
        Vector3 forward = currentRotation * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
            forward = Vector3.forward;
        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    void RespawnCar(Vector3 position, Quaternion rotation)
    {
        if (carRigidbody != null)
        {
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
        }

        carTransform.position = position;
        carTransform.rotation = rotation;
    }
}
