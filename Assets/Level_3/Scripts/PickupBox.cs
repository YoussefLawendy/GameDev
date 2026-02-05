using UnityEngine;

// simple marker for spawned boxes
[RequireComponent(typeof(Collider))]
public class PickupBox : MonoBehaviour
{
    [HideInInspector] public int index = -1;

    void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }
}
