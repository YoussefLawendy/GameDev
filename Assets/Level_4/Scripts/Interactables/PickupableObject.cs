using UnityEngine;

namespace Level_4
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class PickupableObject : MonoBehaviour
    {
        public Rigidbody Rb { get; private set; }
        private Collider _col;
        
        [Tooltip("Unique identifier for this item (e.g., 'pocketwatch', 'key', etc.)")]
        public string itemID = "";
        
        [Tooltip("If true, this object will be reparented to the time root on Start")]
        [SerializeField] private bool assignToCurrentTimeOnStart = true;
        
        private float _originalDrag;
        private float _originalAngularDrag;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
            
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        private void Start()
        {
            if (assignToCurrentTimeOnStart && TimeManager.Instance != null)
            {
                transform.SetParent(TimeManager.Instance.CurrentTimeRoot);
            }
        }

        public void OnPickedUp()
        {
            _originalDrag = Rb.linearDamping;
            _originalAngularDrag = Rb.angularDamping;

            Rb.useGravity = false;
            Rb.isKinematic = false;
            
            Rb.linearDamping = 10f;
            Rb.angularDamping = 5f;
        }

        public void OnDropped(Vector3 throwDirection)
        {
            Rb.useGravity = true;
            Rb.isKinematic = false;
            Rb.linearDamping = _originalDrag;
            Rb.angularDamping = _originalAngularDrag;

            if (TimeManager.Instance != null)
            {
                transform.SetParent(TimeManager.Instance.CurrentTimeRoot);
            }
            else
            {
                transform.SetParent(null);
            }

            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.AddForce(throwDirection * 4f, ForceMode.Impulse);
        }
    }
}