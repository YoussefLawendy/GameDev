using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public bool useEvents;

    [SerializeField] public string promptMassage;


    public virtual string OnLook()
    {
        return promptMassage;
    }

    public void BaseInteract()
    {
        if (useEvents)
        {
            InteractionEvent evt = GetComponent<InteractionEvent>();
            if (evt != null)
            {
                evt.OnInterac.Invoke();
            }
            else
            {
                Debug.LogWarning($"{name} has UseEvents enabled but no InteractionEvent");
            }
        }

        Interact();
    }
    protected virtual void Interact()
    {

    }

}
