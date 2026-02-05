using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ParkingArea : MonoBehaviour
{
    public int index = 0;
    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        // we rely on trigger-based detection here
        if (col != null) col.isTrigger = true;
    }

    // returns true if the car's full bounds in X/Z are inside this parking bounds
    public bool IsCarInsideXZ(Transform car)
    {
        if (col == null) return false;
        Bounds parkingBounds = col.bounds;

        // compute combined bounds of all colliders on the car (root + children)
        Collider[] carCols = car.GetComponentsInChildren<Collider>();
        if (carCols == null || carCols.Length == 0)
        {
            // fallback to using the car position
            Vector3 p = car.position;
            bool insideX = p.x >= parkingBounds.min.x && p.x <= parkingBounds.max.x;
            bool insideZ = p.z >= parkingBounds.min.z && p.z <= parkingBounds.max.z;
            return insideX && insideZ;
        }

        Bounds carBounds = carCols[0].bounds;
        for (int i = 1; i < carCols.Length; i++)
            carBounds.Encapsulate(carCols[i].bounds);

        bool fullyInsideX = carBounds.min.x >= parkingBounds.min.x && carBounds.max.x <= parkingBounds.max.x;
        bool fullyInsideZ = carBounds.min.z >= parkingBounds.min.z && carBounds.max.z <= parkingBounds.max.z;
        return fullyInsideX && fullyInsideZ;
    }

    // called continuously while some collider stays in the parking trigger
    void OnTriggerStay(Collider other)
    {
        // find CarDelivery on the incoming object or its parent (handles car sub-colliders)
        CarDelivery car = other.GetComponentInParent<CarDelivery>();
        if (car == null) return;

        if (DeliveryManager.Instance == null) return;
        if (!DeliveryManager.Instance.IsCorrectParking(index)) return;

        // check X/Z inside bounds using the car's root transform
        Transform carTransform = car.transform;
        if (IsCarInsideXZ(carTransform))
        {
            // wait until the car comes to rest inside the parking area, up to a timeout
            // do not forcibly stop the player; require the whole car bounds to be stationary
            bool started = car.TryParkUntilStopped(maxWaitSeconds: 3f, stopThreshold: 0.1f, stableTime: 0.5f, onParked: () =>
            {
                if (DeliveryManager.Instance != null)
                    DeliveryManager.Instance.TryDeliver(index);
            });
            // if TryParkUntilStopped returned false, the car is already waiting; do nothing
        }
    }

    // optional: draw bounds in editor
    void OnDrawGizmosSelected()
    {
        var c = GetComponent<Collider>();
        if (c == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
