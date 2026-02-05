using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class CameraSwitcher : MonoBehaviour
{
    [SerializeField]
    private CinemachineCamera followCam;
    [SerializeField]
    private CinemachineCamera frontCam;
    [SerializeField]
    private CinemachineCamera sideCam;

    [SerializeField]
    private InputActionReference switchAction;
    private bool followActive = true;
    private int camCount = 3;

    void Start()
    {
        SetFollow();
    }

    public void OnSwitchCamera(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        if (followActive)
        {
            SetFront();
            followActive = false;
        }
        else if (!followActive && frontCam.Priority == 20)
        {
            SetSide();
        }
        else
        {
            SetFollow();
            followActive = true;
        }
    }

    void OnEnable()
    {
        if (switchAction != null && switchAction.action != null)
        {
            switchAction.action.performed += OnSwitchCamera;
            switchAction.action.Enable();
        }
    }

    void OnDisable()
    {
        if (switchAction != null && switchAction.action != null)
        {
            switchAction.action.performed -= OnSwitchCamera;
            switchAction.action.Disable();
        }
    }
   
    void SetFollow()
    {
        followCam.Priority = 20;
        frontCam.Priority = 0;
        sideCam.Priority = 0;
    }

    void SetFront()
    {
        followCam.Priority = 0;
        frontCam.Priority = 20;
        sideCam.Priority = 0;
    }
    void SetSide()
    {
        followCam.Priority = 0;
        frontCam.Priority = 0;
        sideCam.Priority = 20;
    }
}
