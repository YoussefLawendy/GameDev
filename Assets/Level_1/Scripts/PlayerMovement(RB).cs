using UnityEngine;
using System.Collections;

namespace Level_1
{
    public class PlayerMovementRigidbody : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] Animator animator;
        [SerializeField] Animator chaserAnimator;
        [SerializeField] CapsuleCollider mainCollider;
        [SerializeField] SphereCollider rollCollider;
        [SerializeField] Rigidbody rb;
        [SerializeField] private int ReachScore=10000;

        MyInputSystem input;

        [Header("Forward Movement")]
        [SerializeField] float baseForwardSpeed = 6f;
        [SerializeField] float maxSpeed = 10f;
        [SerializeField] float speedIncreaseRate = 0.15f;
        float elapsedTime;
        float currentSpeed;

        [Header("Lane Movement")]
        [SerializeField] float[] laneXPositions = { -3f, 0f, 3f };
        [SerializeField] float laneChangeSpeed = 12f;
        int currentLaneIndex = 1;
        float targetX;

        [Header("Jump & Roll")]
        [SerializeField] float jumpForce = 3f;
        [SerializeField] float rollDownForce = 25f;

        [Header("Ground Check")]
        [SerializeField] Transform groundPosition;
        [SerializeField] LayerMask groundLayer;
        [SerializeField] Vector2 groundBoxSize = new(0.6f, 0.1f);

        [Header("PowerUps ")]
        [SerializeField] RectTransform multiplierPanel;
        [SerializeField] GameObject magnet;
        [SerializeField] GameObject magenticField;
        [SerializeField] SoundData powerUpSound;
        Coroutine magnetRoutine;
        Coroutine multiplierRoutine;


        [Header("UI")]
        [SerializeField] GameObject loseUI;
        [SerializeField] GameObject winUI;
        [SerializeField] RectTransform panel;
        [SerializeField] float resizeDuration = 0.25f;

        [Header("Audio")]
        [SerializeField] SoundData switchLanesSound;
        [SerializeField] SoundData deathSound;
        [SerializeField] SoundData victorySound;

        [SerializeField] GameObject chaser;
        [SerializeField] Transform teleportTarget;

        bool hasWon;
        bool isOnGround;
        bool jumpPressed;
        bool rollRequested;
        bool isRolling;
        public bool gameEnded;

        float lastHorizontalInput;
        float lastVerticalInput;

        Coroutine resizeRoutine;

        // ================= ANIM HASHES =================
        static readonly int LaneLeftHash = Animator.StringToHash("LaneLeft");
        static readonly int LaneRightHash = Animator.StringToHash("LaneRight");
        static readonly int RollHash = Animator.StringToHash("Roll");
        static readonly int JumpHash = Animator.StringToHash("Jump");
        static readonly int WinHash = Animator.StringToHash("Won");

        static readonly int ChaserJumpHash = Animator.StringToHash("isJumping");
        static readonly int ChaserRollHash = Animator.StringToHash("isRolling");
        static readonly int ChaserDeathHash = Animator.StringToHash("isDead");
        static readonly int ChaserLoseHash = Animator.StringToHash("Lost");

        // ================= UNITY =================

        void Awake()
        {
            input = new MyInputSystem();
            targetX = transform.position.x;

            rollCollider.enabled = false;
            mainCollider.enabled = true;
        }

        void OnEnable()
        {
            input.Enable();
            input.Player.Jump.performed += _ => TryJump();
        }

        void OnDisable()
        {
            input.Player.Jump.performed -= _ => TryJump();
            input.Disable();
        }

        void Update()
        {
            if (gameEnded) return;

            elapsedTime += Time.deltaTime;
            currentSpeed = Mathf.Min(baseForwardSpeed + elapsedTime * speedIncreaseRate, maxSpeed);

            isOnGround = Physics.CheckBox(
                groundPosition.position,
                new Vector3(groundBoxSize.x, groundBoxSize.y, 0.5f),
                Quaternion.identity,
                groundLayer
            );

            Vector2 moveInput = input.Player.Move.ReadValue<Vector2>();

            HandleLaneChange(moveInput);
            HandleRollInput(moveInput);
            UpdateAnimatorStates();

            // ✅ WIN CHECK (ONCE)
            if (Score.Instance.GetScore() >= ReachScore)
                Win();
        }

        void FixedUpdate()
        {
            if (gameEnded) return;

            float newX = Mathf.MoveTowards(rb.position.x, targetX, laneChangeSpeed * Time.fixedDeltaTime);

            rb.MovePosition(new Vector3(
                newX,
                rb.position.y,
                rb.position.z + currentSpeed * Time.fixedDeltaTime
            ));

            if (jumpPressed && isOnGround)
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                jumpPressed = false;
            }
        }

        // ================= GAME STATES =================

        void Win()
        {
            if (hasWon) return;   // 🔴 NEW
            hasWon = true;        // 🔴 NEW

            gameEnded = true;

            input.Disable();
            baseForwardSpeed = 0;
            speedIncreaseRate = 0;

            AudioManager.Instance.StopBackgroundMusic();
            AudioManager.Instance.PlaySFX(victorySound);

            animator.SetTrigger(WinHash);
            chaserAnimator.SetTrigger(ChaserLoseHash);

            StartCoroutine(DelayBeforeTeleport());
        }


        void GameOver()
        {
            if (gameEnded) return;

            gameEnded = true;

            input.Disable();
            baseForwardSpeed = 0;
            speedIncreaseRate = 0;

            animator.SetBool("isDead", true);
            chaserAnimator.SetTrigger(ChaserDeathHash);

            AudioManager.Instance.PlaySFX(deathSound);
            AudioManager.Instance.StopBackgroundMusic();

            ResizePanel(1f);
            StartCoroutine(DelayBeforeLoseUI());
        }

        // ================= ACTIONS =================

        void TryJump()
        {
            if (!isOnGround || gameEnded) return;

            jumpPressed = true;
            animator.SetTrigger(JumpHash);
            chaserAnimator.SetTrigger(ChaserJumpHash);
        }

        void StartRoll()
        {
            if (isRolling || gameEnded) return;

            isRolling = true;

            mainCollider.enabled = false;
            rollCollider.enabled = true;

            if (!isOnGround)
            {
                rb.linearVelocity = new Vector3(
                    rb.linearVelocity.x,
                    -rollDownForce,
                    rb.linearVelocity.z
                );
            }

            animator.SetTrigger(RollHash);
            chaserAnimator.SetTrigger(ChaserRollHash);
        }

        public void EndRoll()
        {
            isRolling = false;
            rollCollider.enabled = false;
            mainCollider.enabled = true;
        }

        void HandleLaneChange(Vector2 input)
        {
            if (input.x > 0.5f && lastHorizontalInput <= 0.5f)
            {
                ChangeLane(1);
                animator.SetTrigger(LaneRightHash);
            }
            else if (input.x < -0.5f && lastHorizontalInput >= -0.5f)
            {
                ChangeLane(-1);
                animator.SetTrigger(LaneLeftHash);
            }

            lastHorizontalInput = input.x;
        }

        void HandleRollInput(Vector2 input)
        {
            if (input.y < -0.5f && lastVerticalInput >= -0.5f && !isRolling)
                rollRequested = true;

            if (rollRequested)
            {
                StartRoll();
                rollRequested = false;
            }

            lastVerticalInput = input.y;
        }

        void UpdateAnimatorStates()
        {
            float yVel = rb.linearVelocity.y;

            animator.SetBool("isGrounded", isOnGround);
            animator.SetBool("isJumping", !isOnGround && yVel > 0.1f);
            animator.SetBool("isFalling", !isOnGround && yVel < -0.1f);
            animator.SetBool("isRunning", isOnGround);
        }

        void ChangeLane(int dir)
        {
            int newLane = currentLaneIndex + dir;
            if (newLane < 0 || newLane >= laneXPositions.Length) return;

            AudioManager.Instance.PlaySFX(switchLanesSound);
            currentLaneIndex = newLane;
            targetX = laneXPositions[currentLaneIndex];
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("obstacle"))
                GameOver();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gameEnded) return;

            if (other.gameObject.CompareTag("Multiplier"))
            {
                AudioManager.Instance.PlaySFX(powerUpSound);
                other.gameObject.SetActive(false);

                multiplierPanel.gameObject.SetActive(true);
                Score.Instance.MultiplyScoreBy2();

                if (multiplierRoutine != null)
                    StopCoroutine(multiplierRoutine);

                multiplierRoutine = StartCoroutine(DisablePanelAfterDelay());
            }
            else if (other.gameObject.CompareTag("Magnet"))
            {
                AudioManager.Instance.PlaySFX(powerUpSound);
                other.gameObject.SetActive(false);

                magnet.SetActive(true);
                magenticField.SetActive(true);

                if (magnetRoutine != null)
                    StopCoroutine(magnetRoutine);

                magnetRoutine = StartCoroutine(MagnetTime());
            }

            IEnumerator MagnetTime()
            {
                yield return new WaitForSeconds(15f);
                magenticField.SetActive(false);
                magnet.SetActive(false);
            }

            IEnumerator DisablePanelAfterDelay()
            {
                yield return new WaitForSeconds(15f);
                multiplierPanel.gameObject.SetActive(false);
                Score.Instance.ResetMultiplier();
            }
        }


        // ================= UI =================

        IEnumerator DelayBeforeTeleport()
        {
            yield return new WaitForSeconds(5f);

            // Stop animation from moving the player
            //animator.applyRootMotion = false;
            //animator.enabled = false;

            // -------------------------------
            // Shift lanes BEFORE assigning targetX
            laneXPositions[0] = -50.23f;
            laneXPositions[1] = 2.27f - 50f;
            laneXPositions[2] = 4.77f - 50f;

            // -------------------------------
            // Set player lane
            currentLaneIndex = 1; // middle lane
            targetX = laneXPositions[currentLaneIndex];

            // Teleport player to the spawn position + lane X
            Vector3 spawnPos = teleportTarget.position;
            spawnPos.x = targetX; // lane-aligned X
            transform.position = spawnPos;

            animator.enabled = true;

            // -------------------------------
            // Reset gameplay
            chaser.SetActive(false);
            gameEnded = false;
            elapsedTime = 0f;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            baseForwardSpeed = 10f;
            input.Enable();
        }
        IEnumerator DelayBeforeLoseUI()
        {
            yield return new WaitForSeconds(5f);
            loseUI.SetActive(true);
        }

        public void ResizePanel(float targetWidth)
        {
            if (resizeRoutine != null)
                StopCoroutine(resizeRoutine);

            resizeRoutine = StartCoroutine(ResizeWidth(targetWidth));
        }

        IEnumerator ResizeWidth(float targetWidth)
        {
            float start = panel.rect.width;
            float time = 0f;

            while (time < resizeDuration)
            {
                time += Time.deltaTime;
                panel.SetSizeWithCurrentAnchors(
                    RectTransform.Axis.Horizontal,
                    Mathf.Lerp(start, targetWidth, time / resizeDuration)
                );
                yield return null;
            }

            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }
    }
}
