using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class PlayerMotor : MonoBehaviour
{
    private CharacterController controller;
    private Animator animator;

    private bool isJumping;
    private Vector3 velocity;
    // Movement
    public float speed = 6f;
    public float gravity = -9.81f;
    public float jumpHeight = 3f;
    Vector3 playerVelocity;
    bool IsGrounded;

    // Crouch
    public float crouchHeight = 1f;
    public float crouchTime = 0.25f;
    public float crouchDuration = 0.25f;
    float originalHeight;
    float crouchTimer;
    bool isCrouching;
    bool LerpCrouch;

    public float walkSpeed = 5f;
    public float sprintSpeed = 10f;


    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        originalHeight = controller.height;
    }


    void Update()
    {
        IsGrounded = controller.isGrounded;
        // Reset jump when grounded
        if (IsGrounded && velocity.y < 0)
        {
            velocity.y = -1f; // keeps player grounded
            animator.SetBool("IsJumping", false);
        }

        // Apply gravity
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (LerpCrouch)
        {
            crouchTimer += Time.deltaTime;
            float p = crouchTimer / crouchDuration;
            p = p * p;
            if (isCrouching)
            {
                controller.height = Mathf.Lerp(originalHeight, crouchHeight, p);
            }
            else
            {
                controller.height = Mathf.Lerp(crouchHeight, originalHeight, p);
            }
            if (p >= 1f)
            {
                LerpCrouch = false;
                crouchTimer = 0f;
            }
        }

    }

    public void ProcessMove(Vector2 input)
    {
        Vector3 moveDirection = new Vector3(input.x, 0, input.y);
        controller.Move(transform.TransformDirection(moveDirection) * Time.deltaTime * speed);

        // Run / Idle animation
        float moveAmount = moveDirection.magnitude;
        animator.SetFloat("Speed", moveAmount);
        
        // Gravity
        playerVelocity.y += gravity * Time.deltaTime;
        controller.Move(playerVelocity * Time.deltaTime);
        if (IsGrounded && playerVelocity.y < 0)
        {
            playerVelocity.y = -2f;
        }
    }

    public void Jump()
    {
        if (IsGrounded)
        {
            playerVelocity.y = Mathf.Sqrt(jumpHeight * -1.0f * gravity);
            animator.SetBool("IsJumping", true);
        }
    }

    public void SetSprint(bool value)
    {
        speed = value ? sprintSpeed : walkSpeed;
    }


    public void SetCrouch(bool value)
    {
        isCrouching = value;
        crouchTimer = 0f;
        LerpCrouch = true;
    }

}
