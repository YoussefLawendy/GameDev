using UnityEngine;

namespace Level_4
{
    [RequireComponent(typeof(Collider))]
    public class PuzzleDoor : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The MeshRenderer to hide/show. If empty, tries to find one on this object.")]
        [SerializeField] private Renderer doorRenderer;
        
        [Tooltip("The Collider to enable/disable. If empty, uses the one on this object.")]
        [SerializeField] private Collider doorCollider;

        [Header("Settings")]
        [SerializeField] private bool startOpen = false;

        [Header("Audio")]
        [SerializeField] private AudioClip doorStateChangeSound;

        private bool _isOpen;

        private void Awake()
        {
            if (doorRenderer == null) doorRenderer = GetComponent<Renderer>();
            if (doorCollider == null) doorCollider = GetComponent<Collider>();
        }

        private void Start()
        {
            _isOpen = startOpen;
            ApplyState();
        }

        public void SetOpen(bool open)
        {
            if (_isOpen == open) return;

            _isOpen = open;
            ApplyState();

            if (AudioManager.Instance != null && doorStateChangeSound != null)
            {
                AudioManager.Instance.PlayOneShot(doorStateChangeSound);
            }
        }

        private void ApplyState()
        {
            bool isActive = !_isOpen;

            if (doorRenderer) doorRenderer.enabled = isActive;
            if (doorCollider) doorCollider.enabled = isActive;
        }
    }
}