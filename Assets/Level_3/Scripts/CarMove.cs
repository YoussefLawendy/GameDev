using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class CarMove : MonoBehaviour
{
    [Header("Engine Audio Clips")]
    public AudioClip idleEngineClip;
    public AudioClip runningEngineClip;
    
    [Header("Background Music")]
    [Tooltip("Optional: Background music for this level - will be played via AudioManager")]
    public AudioClip backgroundMusic;
    
    [Header("Engine Audio Settings")]
    [Range(0.5f, 2f)]
    public float idlePitch = 0.8f;
    [Range(0.5f, 2f)]
    public float maxRunningPitch = 1.5f;
    [Range(0.1f, 1f)]
    public float audioTransitionSpeed = 0.3f;
    [Range(0f, 1f)]
    public float engineVolumeMultiplier = 0.7f;

    // Engine audio state (managed locally but respects AudioManager settings)
    private float targetPitch = 1f;
    private float currentCrossfade = 0f; // 0 = idle, 1 = running
    
    // Audio sources created at runtime for engine sounds
    private AudioSource idleEngineSource;
    private AudioSource runningEngineSource;
    private bool audioInitialized = false;

    [Header("Wheel Colliders")]
    public WheelCollider frontLeft;
    public WheelCollider frontRight;
    public WheelCollider rearLeft;
    public WheelCollider rearRight;

    [Header("Wheel Meshes")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Motor Settings")]
    public float motorPower = 1500f;     // Nm-ish torque applied to rear wheels
    public float maxSpeed = 50f;         // km/h

    [Header("Steering Settings (visual only)")]
    public float maxSteeringAngle = 35f;
    public float steeringSmoothSpeed = 5f;

    [Header("Car Yaw Rotation")]
    [Tooltip("How quickly the car body yaws when steering input is given. Tweak to taste.")]
    public float rotationSpeed = 3f;

    [Header("Braking Settings")]
    public float brakeTorque = 3000f;      // front brake torque
    public float handbrakeTorque = 5000f;  // rear brake torque for handbrake

    [Header("Downforce & Stability")]
    public float downforce = 100f;
    public float antiRollForce = 5000f;

    [Header("Drift Settings")]
    [Tooltip("Sideways stiffness used while drifting (lower -> more slide)")]
    public float driftSidewaysStiffness = 0.5f;
    [Tooltip("Normal sideways stiffness")]
    public float normalSidewaysStiffness = 1.2f;

    [Header("Input")]
    public InputActionReference moveAction;   // Vector2: x = steer, y = throttle (-1..1)
    public InputActionReference brakeAction;  // float (0/1) or button

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool isBraking;
    private float currentSteerAngle;
    private float currentSpeedKmh;

    // store the original sideways stiffness so we can restore reliably
    private float originalRearStiffness = -1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.5f, 0);
    }

    void Start()
    {
        Physics.gravity = new Vector3(0, -40f, 0);
        // cache original stiffness from one rear wheel (assume both equal)
        if (rearLeft != null)
            originalRearStiffness = rearLeft.sidewaysFriction.stiffness;
        else
            originalRearStiffness = normalSidewaysStiffness;
            
        // Initialize audio through AudioManager
        InitializeAudioWithManager();
    }

    void InitializeAudioWithManager()
    {
        // Wait for AudioManager instance to be available
        if (AudioManager.Instance == null)
        {
            // AudioManager not yet available, try again next frame
            Invoke(nameof(InitializeAudioWithManager), 0.1f);
            return;
        }

        // Start background music if assigned
        if (backgroundMusic != null)
        {
            AudioManager.Instance.PlayMusic(backgroundMusic);
        }

        // Setup engine audio sources
        SetupEngineAudioSources();
        audioInitialized = true;
    }

    void SetupEngineAudioSources()
    {
        // Get the AudioMixerGroup from AudioManager if available
        UnityEngine.Audio.AudioMixerGroup sfxGroup = null;
        if (AudioManager.Instance != null && AudioManager.Instance.sfxSource != null)
        {
            sfxGroup = AudioManager.Instance.sfxSource.outputAudioMixerGroup;
        }

        // Create idle engine audio source
        if (idleEngineClip != null)
        {
            idleEngineSource = gameObject.AddComponent<AudioSource>();
            idleEngineSource.clip = idleEngineClip;
            idleEngineSource.loop = true;
            idleEngineSource.playOnAwake = false;
            idleEngineSource.spatialBlend = 0f; // 2D sound for engine
            idleEngineSource.outputAudioMixerGroup = sfxGroup;
            idleEngineSource.pitch = idlePitch;
            idleEngineSource.volume = GetSFXVolume() * engineVolumeMultiplier;
            idleEngineSource.Play();
        }

        // Create running engine audio source
        if (runningEngineClip != null)
        {
            runningEngineSource = gameObject.AddComponent<AudioSource>();
            runningEngineSource.clip = runningEngineClip;
            runningEngineSource.loop = true;
            runningEngineSource.playOnAwake = false;
            runningEngineSource.spatialBlend = 0f; // 2D sound for engine
            runningEngineSource.outputAudioMixerGroup = sfxGroup;
            runningEngineSource.pitch = idlePitch;
            runningEngineSource.volume = 0f; // Start silent, crossfade will handle it
            runningEngineSource.Play();
        }
    }

    /// <summary>
    /// Gets the current SFX volume from AudioManager (respects user settings)
    /// </summary>
    float GetSFXVolume()
    {
        if (AudioManager.Instance != null && AudioManager.Instance.sfxSource != null)
        {
            return AudioManager.Instance.sfxSource.volume;
        }
        return 1f;
    }

    void OnEnable()
    {
        if (moveAction?.action != null) moveAction.action.Enable();
        if (brakeAction?.action != null) brakeAction.action.Enable();
    }

    void OnDisable()
    {
        if (moveAction?.action != null) moveAction.action.Disable();
        if (brakeAction?.action != null) brakeAction.action.Disable();
    }

    void Update()
    {
        UpdateEngineAudio();
    }

    void UpdateEngineAudio()
{
    if (!audioInitialized) return;
    if (idleEngineSource == null && runningEngineSource == null) return;

    // Get current SFX volume from AudioManager (respects user's volume settings)
    float sfxVolume = Mathf.Clamp01(GetSFXVolume());

    // Throttle intensity (absolute for forward/reverse)
    float throttleInput = Mathf.Abs(moveInput.y);

    // Speed factor (0..1)
    float speedFactor = Mathf.Clamp01(currentSpeedKmh / Mathf.Max(0.0001f, maxSpeed));

    // Target crossfade: prefer throttle, but also allow speed to influence it
    float targetCrossfade = Mathf.Clamp01(Mathf.Max(throttleInput, speedFactor * 0.9f));

    // Move towards target (deterministic smoothing)
    currentCrossfade = Mathf.MoveTowards(currentCrossfade, targetCrossfade, Time.deltaTime / Mathf.Max(0.001f, audioTransitionSpeed));

    // Calculate pitch based on speed and throttle (same idea as before)
    float basePitch = Mathf.Lerp(idlePitch, maxRunningPitch, speedFactor);
    float throttleBoost = throttleInput * 0.25f; // small extra pitch when accelerating
    targetPitch = Mathf.Clamp(basePitch + throttleBoost, idlePitch, maxRunningPitch + 0.3f);

    // --- Increase overall loudness with speed/throttle so the engine actually gets louder when moving ---
    // dynamicGain ranges from 1.0 (idle) up to about 1.6 when at high speed/throttle.
    float dynamicGain = Mathf.Lerp(1f, 1.6f, Mathf.Clamp01(Mathf.Max(throttleInput, speedFactor)));

    // baseVolume is your effective SFX volume for the engine sources
    float baseVolume = sfxVolume * engineVolumeMultiplier * dynamicGain;
    baseVolume = Mathf.Clamp01(baseVolume);

    // linear (additive) crossfade: running gets louder as crossfade increases
    float idleVolume = baseVolume * (1f - currentCrossfade);
    float runningVolume = baseVolume * currentCrossfade;

    // Apply volumes and smoothed pitch
    if (idleEngineSource != null)
    {
        idleEngineSource.volume = idleVolume;
        idleEngineSource.pitch = Mathf.Lerp(idleEngineSource.pitch, targetPitch, Time.deltaTime * 5f);
    }

    if (runningEngineSource != null)
    {
        runningEngineSource.volume = runningVolume;
        runningEngineSource.pitch = Mathf.Lerp(runningEngineSource.pitch, targetPitch, Time.deltaTime * 5f);
    }
}


    void FixedUpdate()
    {
        ReadInput();

        // current speed in km/h
        currentSpeedKmh = rb.linearVelocity.magnitude * 3.6f;

        HandleDrift();
        HandleMotor();
        HandleSteering();      // now visual only (computes currentSteerAngle)
        ApplyBodyYawRotation(); // rotate the car based on steer input + speed (physics-friendly)
        HandleBraking();
        ApplyDownforce();
        ApplyAntiRoll();
        UpdateWheelMeshes();
        ClampTopSpeed();
    }

    void ReadInput()
    {
        if (moveAction?.action != null && moveAction.action.enabled)
            moveInput = moveAction.action.ReadValue<Vector2>();
        else
            moveInput = Vector2.zero;

        if (brakeAction?.action != null && brakeAction.action.enabled)
        {
            // supports button (0/1) or float
            float b = brakeAction.action.ReadValue<float>();
            isBraking = b > 0.1f;
        }
        else
        {
            isBraking = false;
        }
    }

    void HandleMotor()
    {
        float throttle = Mathf.Clamp(moveInput.y, -1f, 1f);

        // If braking (handbrake) or reversing while forward, cut motor torque to avoid fighting brakes
        bool applyMotor = true;
        if (isBraking) applyMotor = false;
        if (throttle < 0f && GetForwardSpeed() > 1f) applyMotor = false; // braking when throttle negative

        if (applyMotor && currentSpeedKmh < maxSpeed)
        {
            float torque = throttle * motorPower;
            if (rearLeft != null) rearLeft.motorTorque = torque;
            if (rearRight != null) rearRight.motorTorque = torque;
        }
        else
        {
            if (rearLeft != null) rearLeft.motorTorque = 0f;
            if (rearRight != null) rearRight.motorTorque = 0f;
        }
    }

    void HandleSteering()
    {
        float steerInput = Mathf.Clamp(moveInput.x, -1f, 1f);

        // reduce steering at high speed for stability (same as before)
        float speedFactor = Mathf.Clamp01(1f - (currentSpeedKmh / maxSpeed) * 0.5f);
        float targetSteer = steerInput * maxSteeringAngle * speedFactor;

        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetSteer, Time.fixedDeltaTime * steeringSmoothSpeed);

        // IMPORTANT: we DO NOT set frontLeft.steerAngle or frontRight.steerAngle.
        // leaving colliders' steer angle alone ensures steering does NOT directly affect WheelCollider-based physics.
        // The wheel meshes will be visually rotated using currentSteerAngle in UpdateWheelMeshes().
    }

    void ApplyBodyYawRotation()
    {
        // Determine forward/reverse sign using velocity projected on car forward (m/s)
        float forwardSpeed = GetForwardSpeed(); // m/s relative to car forward
        if (Mathf.Abs(forwardSpeed) < 0.1f) return; // don't yaw if nearly stopped

        // fraction of speed relative to max (use m/s)
        float maxSpeedMs = maxSpeed / 3.6f;
        float speedFraction = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(0.1f, maxSpeedMs));

        // influence of the visual steer angle (currentSteerAngle) on yaw
        // multiply by rotationSpeed to allow tuning how strongly car body turns.
        // multiply by sign of forwardSpeed so reversing behaves correctly (turning is mirrored).
        float yawDegrees = currentSteerAngle * rotationSpeed * speedFraction * Time.fixedDeltaTime * Mathf.Sign(forwardSpeed);

        // Apply rotation using Rigidbody to cooperate with physics
        Quaternion deltaRot = Quaternion.Euler(0f, yawDegrees, 0f);
        rb.MoveRotation(rb.rotation * deltaRot);
    }

    void HandleDrift()
    {
        if (rearLeft == null || rearRight == null) return;

        // When braking at speed, reduce rear sideways stiffness to encourage oversteer/drift
        float targetStiffness = (isBraking && currentSpeedKmh > 20f) ? driftSidewaysStiffness : (originalRearStiffness > 0f ? originalRearStiffness : normalSidewaysStiffness);

        // Set individually to avoid unexpected shared references
        WheelFrictionCurve wl = rearLeft.sidewaysFriction;
        wl.stiffness = targetStiffness;
        rearLeft.sidewaysFriction = wl;

        WheelFrictionCurve wr = rearRight.sidewaysFriction;
        wr.stiffness = targetStiffness;
        rearRight.sidewaysFriction = wr;
    }

    void HandleBraking()
    {
        float frontBrake = 0f;
        float rearBrake = 0f;

        if (isBraking)
        {
            // full handbrake (rear) + front brake to help initiate skid
            frontBrake = brakeTorque * 0.6f; // some front braking too (tweakable)
            rearBrake = handbrakeTorque;
        }
        else if (moveInput.y < 0f && GetForwardSpeed() > 1f)
        {
            // throttle reversed while moving forward -> treat as braking on front wheels
            frontBrake = brakeTorque;
            rearBrake = 0f;
        }

        // apply front brakes
        if (frontLeft != null) frontLeft.brakeTorque = frontBrake;
        if (frontRight != null) frontRight.brakeTorque = frontBrake;

        // apply rear brakes (handbrake or none)
        if (rearLeft != null) rearLeft.brakeTorque = rearBrake;
        if (rearRight != null) rearRight.brakeTorque = rearBrake;
    }

    float GetForwardSpeed()
    {
        // forward speed in m/s relative to car forward direction
        return Vector3.Dot(rb.linearVelocity, transform.forward);
    }

    void ApplyDownforce()
    {
        float force = downforce * (rb.linearVelocity.magnitude);
        rb.AddForce(-transform.up * force);
    }

    void ApplyAntiRoll()
    {
        if (frontLeft == null || frontRight == null || rearLeft == null || rearRight == null || rb == null) return;

        ApplyAntiRollToAxle(frontLeft, frontRight);
        ApplyAntiRollToAxle(rearLeft, rearRight);
    }

    void ApplyAntiRollToAxle(WheelCollider leftWheel, WheelCollider rightWheel)
    {
        WheelHit hit;
        float travelL = 1f;
        float travelR = 1f;

        bool groundedL = leftWheel.GetGroundHit(out hit);
        if (groundedL)
        {
            Vector3 localPoint = leftWheel.transform.InverseTransformPoint(hit.point);
            travelL = (-localPoint.y - leftWheel.radius) / leftWheel.suspensionDistance;
        }

        bool groundedR = rightWheel.GetGroundHit(out hit);
        if (groundedR)
        {
            Vector3 localPoint = rightWheel.transform.InverseTransformPoint(hit.point);
            travelR = (-localPoint.y - rightWheel.radius) / rightWheel.suspensionDistance;
        }

        float antiRoll = (travelL - travelR) * antiRollForce;

        if (groundedL)
            rb.AddForceAtPosition(leftWheel.transform.up * -antiRoll, leftWheel.transform.position);
        if (groundedR)
            rb.AddForceAtPosition(rightWheel.transform.up * antiRoll, rightWheel.transform.position);
    }

    void UpdateWheelMeshes()
    {
        UpdateWheelMesh(frontLeft, frontLeftMesh);
        UpdateWheelMesh(frontRight, frontRightMesh);
        UpdateWheelMesh(rearLeft, rearLeftMesh);
        UpdateWheelMesh(rearRight, rearRightMesh);
    }

   void UpdateWheelMesh(WheelCollider collider, Transform mesh)
{
    if (collider == null || mesh == null) return;

    Vector3 pos;
    Quaternion rot;
    collider.GetWorldPose(out pos, out rot);


    // Visual steering only for front wheels
    float visualSteer = 0f;
    if (collider == frontLeft || collider == frontRight)
        visualSteer = currentSteerAngle;

    // rot already contains the wheel spin and the collider steer.
    // Extract spin (X) and tilt (Z) from rot, but use the car's yaw + visualSteer for Y.
    Vector3 rotE = rot.eulerAngles;
    float spinX = rotE.x;
    float tiltZ = rotE.z;
    float yawY = transform.eulerAngles.y + visualSteer;

    mesh.rotation = Quaternion.Euler(spinX, yawY, 0);
}

    void ClampTopSpeed()
    {
        // clamp velocity to maxSpeed (convert km/h to m/s)
        float maxSpeedMs = maxSpeed / 3.6f;
        if (rb.linearVelocity.magnitude > maxSpeedMs)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeedMs;
        }
    }

    /// <summary>
    /// Stop the engine audio (useful when car is destroyed/disabled)
    /// </summary>
    public void StopEngineAudio()
    {
        if (idleEngineSource != null)
        {
            idleEngineSource.Stop();
        }
        if (runningEngineSource != null)
        {
            runningEngineSource.Stop();
        }
    }

    /// <summary>
    /// Restart engine audio after it was stopped
    /// </summary>
    public void RestartEngineAudio()
    {
        if (idleEngineSource != null)
        {
            idleEngineSource.Play();
        }
        if (runningEngineSource != null)
        {
            runningEngineSource.Play();
        }
    }

    /// <summary>
    /// Stop background music via AudioManager
    /// </summary>
    public void StopBackgroundMusic()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBackgroundMusic();
        }
    }

    void OnDestroy()
    {
        // Stop background music when scene changes
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBackgroundMusic();
        }
        
        // Clean up the dynamically created audio sources
        if (idleEngineSource != null)
        {
            Destroy(idleEngineSource);
        }
        if (runningEngineSource != null)
        {
            Destroy(runningEngineSource);
        }
    }
}