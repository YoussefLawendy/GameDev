using UnityEngine;
#if ENABLE_INPUT_SYSTEM 
using UnityEngine.InputSystem;
#endif

namespace Level_4
{
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] private Transform CameraRoot;
        [SerializeField] private Transform HoldPoint;
        [SerializeField] private CharacterController playerController; 
        
        [Header("Settings")]
        [SerializeField] private float pickupRange = 3f;
        [SerializeField] private float holdDistance = 2.0f;
        [SerializeField] private float moveSpeed = 25f;
        [SerializeField] private float rotationSpeed = 5f;
        [SerializeField] private float recenterSpeed = 2.0f;
        
        [SerializeField] private LayerMask interactLayers;

        [Header("Physics & Weight")]
        [SerializeField] private float weightPenaltyMultiplier = 0.05f; 

        private StarterAssetsInputs _input;
        private ThirdPersonController _movementController;
        private PickupableObject _currentHeldObject;
        
        // State
        private IInteractable _lastInteractable;
        private PickupableObject _lastPickupable;
        private Vector3 _defaultHoldLocalPos;

        private void Start()
        {
            _input = GetComponent<StarterAssetsInputs>();
            _movementController = GetComponent<ThirdPersonController>();
            
            if(playerController == null) playerController = GetComponent<CharacterController>();
            
            if (HoldPoint == null)
            {
                GameObject hp = new GameObject("HoldPoint");
                hp.transform.SetParent(CameraRoot);
                _defaultHoldLocalPos = new Vector3(0, 0, holdDistance);
                hp.transform.localPosition = _defaultHoldLocalPos; 
                HoldPoint = hp.transform;
            }
            else
            {
                _defaultHoldLocalPos = new Vector3(0, 0, holdDistance);
            }
        }

        private void Update()
        {
            CheckForInteractables();
            
            if (_input.interact)
            {
                _input.interact = false;
                if (_currentHeldObject != null) Drop();
                else TryPickup();
            }
        }

        private void DriftHoldPointToCenter()
        {
            HoldPoint.localPosition = Vector3.Lerp(
                HoldPoint.localPosition, 
                _defaultHoldLocalPos, 
                Time.deltaTime * recenterSpeed
            );
        }

        private void FixedUpdate()
        {
            if (_currentHeldObject != null)
            {
                MoveHeldObject();
            }
        }

        private void MoveHeldObject()
        {
            Rigidbody rb = _currentHeldObject.Rb;
            
            Vector3 directionToHold = HoldPoint.position - _currentHeldObject.transform.position;
            float distance = directionToHold.magnitude;

            // If very close, stop moving to prevent jitter
            if (distance < 0.05f)
            {
                rb.linearVelocity = Vector3.zero;
            }
            else
            {
                rb.linearVelocity = directionToHold.normalized * (distance * moveSpeed);
            }

            Quaternion targetRotation = HoldPoint.rotation;
            Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * rotationSpeed);
            rb.MoveRotation(nextRotation);
        }

        private void TryPickup()
        {
            RaycastHit hit;
            if (Physics.Raycast(CameraRoot.position, CameraRoot.forward, out hit, pickupRange, interactLayers))
            {
                if (hit.collider.TryGetComponent(out IInteractable interactable))
                {
                    interactable.OnInteract();
                    return; 
                }

                if (hit.collider.TryGetComponent(out PickupableObject item))
                {
                    Grab(item);
                }
            }
        }

        private void Grab(PickupableObject item)
        {
            _currentHeldObject = item;
            
            HoldPoint.position = item.transform.position;
            HoldPoint.rotation = item.transform.rotation;
            
            _currentHeldObject.transform.SetParent(null);
            _currentHeldObject.OnPickedUp();

            if (playerController != null)
            {
                Collider itemCol = item.GetComponent<Collider>();
                if (itemCol) Physics.IgnoreCollision(playerController, itemCol, true);
            }

            if (_movementController != null)
            {
                float mass = item.Rb.mass;
                float speedFactor = 1.0f - (mass * weightPenaltyMultiplier);
                _movementController.SpeedModifier = speedFactor;
            }
        }

        private void Drop()
        {
            if (_currentHeldObject == null) return;
    
            if (playerController != null)
            {
                Collider itemCol = _currentHeldObject.GetComponent<Collider>();
                if (itemCol) Physics.IgnoreCollision(playerController, itemCol, false);
            }

            _currentHeldObject.OnDropped(CameraRoot.forward);
            
            if (_movementController != null) _movementController.SpeedModifier = 1.0f;
            
            _currentHeldObject = null;
            
            HoldPoint.localPosition = _defaultHoldLocalPos;
        }

        private void CheckForInteractables()
        {
            RaycastHit hit;
            if (Physics.Raycast(CameraRoot.position, CameraRoot.forward, out hit, pickupRange, interactLayers))
            {
                if (hit.collider.TryGetComponent(out IInteractable interactable))
                {
                    if (_lastInteractable != interactable)
                    {
                        _lastInteractable = interactable;
                        _lastPickupable = null;
                        if (UIManager.Instance != null) UIManager.Instance.ShowInteractionPrompt(interactable.GetInteractionPrompt());
                    }
                    return;
                }
                
                if (hit.collider.TryGetComponent(out PickupableObject item))
                {
                    if (_lastPickupable != item)
                    {
                        _lastPickupable = item;
                        _lastInteractable = null;
                        if (UIManager.Instance != null) UIManager.Instance.ShowInteractionPrompt("Press E to Pickup");
                    }
                    return;
                }
            }
            
            if (_lastInteractable != null || _lastPickupable != null)
            {
                _lastInteractable = null;
                _lastPickupable = null;
                if (UIManager.Instance != null) UIManager.Instance.HideInteractionPrompt();
            }
        }
        
        private void OnDrawGizmos()
        {
            if(CameraRoot)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(CameraRoot.position, CameraRoot.forward * pickupRange);
            }
        }
    }
}