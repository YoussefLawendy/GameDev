using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    private InputSystem_Actions inputActions;
    private InputSystem_Actions.PlayerActions playerActions;

    private PlayerMotor motor;
    private PlayerLook look;

    void Awake()
    {
        inputActions = new InputSystem_Actions();
        playerActions = inputActions.Player;

        motor = GetComponent<PlayerMotor>();
        look = GetComponent<PlayerLook>();

        // Jump
        playerActions.Jump.performed += ctx => motor.Jump();

        // Crouch
        playerActions.Crouch.performed += ctx => motor.SetCrouch(true);
        playerActions.Crouch.canceled += ctx => motor.SetCrouch(false);

        // Sprint
        playerActions.Sprint.performed += ctx => motor.SetSprint(true);
        playerActions.Sprint.canceled += ctx => motor.SetSprint(false);
    }

    void FixedUpdate()
    {
        motor.ProcessMove(playerActions.Move.ReadValue<Vector2>());
    }

    void LateUpdate()
    {
        look.ProcessLook(playerActions.Look.ReadValue<Vector2>());
    }

    private void OnEnable()
    {
        playerActions.Enable();
    }

    private void OnDisable()
    {
        playerActions.Disable();
    }

    private void OnDestroy()
    {
        inputActions.Dispose();
    }
}
