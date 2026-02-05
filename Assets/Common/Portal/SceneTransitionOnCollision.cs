using UnityEngine;
using UnityEngine.SceneManagement;
using EasyTransition;
[RequireComponent(typeof(Collider))]
public class SceneTransitionOnCollision : MonoBehaviour
{
    [Tooltip("Collider of this object should be a Trigger if Use Trigger is true.")]
    public bool useTrigger = true;

    [Tooltip("Tag of the object that should trigger the transition.")]
    public string targetTag = "Player";

    [Tooltip("Transition settings object used by your TransitionManager (replace type if different).")]
    public TransitionSettings transitionSettings;

    [Tooltip("Delay (in seconds) passed to TransitionManager.")]
    public float delay = 0f;

    [Tooltip("If true, when at last scene it will wrap to scene index 0. Otherwise it will do nothing at the last scene.")]
    public bool wrapToStart = true;

    private void Reset()
    {
        // Make sure a collider exists and is set properly in the editor:
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = useTrigger;
    }

    private void OnValidate()
    {
        // keep collider's isTrigger consistent with useTrigger while editing
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = useTrigger;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!useTrigger) return;
        if (other.CompareTag(targetTag)) HandleTransition();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (useTrigger) return;
        if (collision.collider.CompareTag(targetTag)) HandleTransition();
    }

    private void HandleTransition()
    {
        var tm = TransitionManager.Instance();
        if (tm == null)
        {
            Debug.LogError("[SceneTransitionOnCollision] TransitionManager.Instance() returned null.");
            return;
        }

        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        int sceneCount = SceneManager.sceneCountInBuildSettings;
        int nextIndex = currentIndex + 1;

        if (nextIndex >= sceneCount)
        {
            if (wrapToStart) nextIndex = 0;
            else
            {
                Debug.LogWarning($"[SceneTransitionOnCollision] Already at last scene (index {currentIndex}). Transition skipped.");
                return;
            }
        }

        // Call the index version you specified
        tm.Transition(nextIndex, transitionSettings, delay);
        Debug.Log($"[SceneTransitionOnCollision] Transitioning from scene {currentIndex} -> {nextIndex} with delay {delay}.");
    }
}
