using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class CarDelivery : MonoBehaviour
{
    Rigidbody rb;
    bool isParking = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = false;
    }

    void Reset()
    {
        Rigidbody r = GetComponent<Rigidbody>();
        if (r == null) r = gameObject.AddComponent<Rigidbody>();
        r.isKinematic = false;
    }

    // pickup logic: when car enters a pickup box trigger
    void OnTriggerEnter(Collider other)
    {
        PickupBox box = other.GetComponentInParent<PickupBox>();
        if (box != null)
        {
            if (DeliveryManager.Instance != null && DeliveryManager.Instance.CanPick(box.index))
            {
                DeliveryManager.Instance.OnPicked();
                Destroy(box.gameObject);
            }
        }
    }

    // Request to wait until the car stops moving (in X/Z and optionally overall)
    // Returns true if a wait coroutine started, false if already waiting
    public bool TryParkUntilStopped(float maxWaitSeconds, float stopThreshold, float stableTime, Action onParked)
    {
        if (isParking) return false;
        StartCoroutine(WaitForStopCoroutine(maxWaitSeconds, stopThreshold, stableTime, onParked));
        return true;
    }

    IEnumerator WaitForStopCoroutine(float maxWaitSeconds, float stopThreshold, float stableTime, Action onParked)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            onParked?.Invoke();
            yield break;
        }

        isParking = true;
        float elapsed = 0f;
        float stableElapsed = 0f;

        while (elapsed < maxWaitSeconds)
        {
            float speed = rb.linearVelocity.magnitude;
            if (speed <= stopThreshold)
            {
                stableElapsed += Time.deltaTime;
                if (stableElapsed >= stableTime)
                {
                    // considered stopped
                    isParking = false;
                    onParked?.Invoke();
                    yield break;
                }
            }
            else
            {
                stableElapsed = 0f;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // timeout without stopping
        isParking = false;
    }
}
