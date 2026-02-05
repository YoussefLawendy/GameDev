using UnityEngine;
using System.Collections.Generic;

namespace Level_4
{
    public class PuzzleButton : MonoBehaviour
    {
        [Header("Puzzle Logic")]
        [Tooltip("The 'itemID' of the PickupableObject required to activate this.")]
        [SerializeField] private string requiredItemID = "Cube_A";

        [Tooltip("The door to control.")]
        [SerializeField] private PuzzleDoor targetDoor;

        [Header("Visual Feedback")]
        [Tooltip("The part of the button that moves down.")]
        [SerializeField] private Transform buttonMesh;
        [SerializeField] private float pressDepth = 0.10f;
        
        [Header("Audio")]
        [SerializeField] private AudioClip clickSound;
        [SerializeField] private AudioClip releaseSound;

        // State Tracking: Track Colliders, not GameObjects
        private HashSet<Collider> _collidersOnButton = new HashSet<Collider>();
        private bool _isPressed = false;
        private Vector3 _initialMeshPos;

        private void Start()
        {
            if (buttonMesh) _initialMeshPos = buttonMesh.localPosition;
        }

        private void Update()
        {
            int removedCount = _collidersOnButton.RemoveWhere(col => 
                col == null || 
                !col.gameObject.activeInHierarchy || 
                !col.enabled 
            );

            if (removedCount > 0)
            {
                UpdateState();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsValidObject(other))
            {
                _collidersOnButton.Add(other);
                UpdateState();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_collidersOnButton.Contains(other))
            {
                _collidersOnButton.Remove(other);
                UpdateState();
            }
        }

        private bool IsValidObject(Collider other)
        {
            if (other.TryGetComponent(out PickupableObject item))
            {
                return item.itemID == requiredItemID;
            }

            return false;
        }

        private void UpdateState()
        {
            bool shouldBePressed = _collidersOnButton.Count > 0;

            if (_isPressed != shouldBePressed)
            {
                _isPressed = shouldBePressed;
                
                if (targetDoor) targetDoor.SetOpen(_isPressed);

                if (buttonMesh)
                {
                    Vector3 targetLocalPos = shouldBePressed 
                        ? _initialMeshPos - new Vector3(0, pressDepth, 0) 
                        : _initialMeshPos;
                    buttonMesh.localPosition = targetLocalPos;
                }

                // 3. Audio
                if (AudioManager.Instance != null)
                {
                    AudioClip clip = _isPressed ? clickSound : releaseSound;
                    AudioManager.Instance.PlayOneShot(clip);
                }
            }
        }
    }
}