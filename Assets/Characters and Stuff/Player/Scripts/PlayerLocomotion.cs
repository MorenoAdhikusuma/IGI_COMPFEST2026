using UnityEngine;

public class PlayerLocomotion : MonoBehaviour
{
    PlayerManager playerManager;
    AnimatorManager animatorManager;
    InputManager inputManager;

    Vector3 moveDirection;
    Transform cameraObject;
    public Rigidbody playerRigidBody;

    [Header("Falling")]
    public float inAirTimer;
    public float leapingVelocity;
    public float fallingVelocity;
    public float rayCastHeightOffset = 0.5f;
    public LayerMask groundLayer;
    public float maxDistance = 1;

    [Header("Movement Flags")]
    public bool isSprinting;
    public bool isGrounded;
    public bool isJumping;
    [Header("Movement Speeds")]
    public float walkingSpeed = 1.5f;
    public float runningSpeed = 5;
    public float sprintingSpeed = 7;
    public float rotationSpeed = 15;

    [Header("Dodge")]
    public bool isInvulnerable;
    public float invulnerabilityDuration = 0.5f;
    public float jumpDiveStartTime = 0.3f;
    private float invulnerabilityTimer;
    private Vector3 rollDirection;

    [Header("Jump Speeds")]
    public float jumpHeight = 2;
    public float gravityIntensity = -15;

    [Header("Attack")]
    public int maxComboSteps = 4;
    public float comboResetTime = 2.5f;
    public float[] attackLockDurations = new float[] { 0.5f, 1f, 0.9f, 1f };
    private int comboStep;
    private float comboResetTimer;
    private float attackLockTimer;
    private bool attackQueued;

    [Header("Jump Attack")]
    public float jumpAttackStartTime = 0.3f;
    public float landingFreezeDuration = 0.2f;
    public float jumpAttackHitWindowStartDelay = 0.15f;
    public float jumpAttackHitWindowDuration = 0.3f;
    private bool hasJumpAttacked;
    private bool isFreezingOnLanding;
    private float landingFreezeTimer;

    [Header("Combat")]
    public WeaponHitbox weaponHitbox;
    public float attackDamage = 10f;
    public float[] hitWindowStartDelays = new float[] { 0.35f, 0.8f, 0.7f, 0.75f };
    public float[] hitWindowDurations = new float[] { 0.3f, 0.4f, 0.4f, 0.4f };
    private float pendingHitWindowDuration;
    private float hitWindowDelayTimer;
    private float hitWindowTimer;

    [Header("Combat Audio")]
    public AudioSource weaponAudioSource;
    public AudioClip[] swingSounds;

    [Header("Combat VFX")]
    public ParticleSystem slashVfx;

    [Header("Combat Stance")]
    public bool isSwordEquipped = true;
    private enum StanceState { None, Battle, Defense }
    private StanceState currentStance = StanceState.None;

    private void Awake()
    {
        playerManager = GetComponent<PlayerManager>();
        animatorManager = GetComponent<AnimatorManager>();
        inputManager = GetComponent<InputManager>();
        playerRigidBody = GetComponent<Rigidbody>();
        playerRigidBody.interpolation = RigidbodyInterpolation.Interpolate;
        playerRigidBody.useGravity = false;
        cameraObject = Camera.main.transform;
    }
    public void HandleAllMovement()
    {
        HandleGravity();
        HandleFallingAndLanding();
        HandleLandingFreeze();
        HandleDodgeInvulnerability();
        HandleComboReset();
        HandleAttackQueue();
        HandleAttackHitDetection();
        HandleCombatStance();
        if (playerManager.isInteracting)
        {
            return;
        }
        HandleMovement();
        HandleRotation();

    }
    private void HandleMovement()
    {
        moveDirection = cameraObject.forward * inputManager.verticalInput;
        moveDirection = moveDirection + cameraObject.right * inputManager.horizontalInput;
        moveDirection.y = 0;
        moveDirection.Normalize();

        if (isSprinting)
        {
            moveDirection = moveDirection * sprintingSpeed;
        }
        else
        {
            if (inputManager.moveAmount >= 0.5f)
            {
                moveDirection = moveDirection * runningSpeed;
            }
            else
            {
                moveDirection = moveDirection * walkingSpeed;
            }
        }

        Vector3 movementVelocity = moveDirection;
        movementVelocity.y = playerRigidBody.linearVelocity.y;

        playerRigidBody.linearVelocity = movementVelocity;
    }

    private void HandleRotation()
    {
        if (isJumping)
        {
            return;
        }
        Vector3 targetDirection = Vector3.zero;
        targetDirection = cameraObject.forward * inputManager.verticalInput;
        targetDirection = targetDirection + cameraObject.right * inputManager.horizontalInput;
        targetDirection.Normalize();
        targetDirection.y = 0;

        if (targetDirection == Vector3.zero)
        {
            targetDirection = transform.forward;
        }

        Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
        Quaternion playerRotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        transform.rotation = playerRotation;
    }

    private void HandleGravity()
    {
        playerRigidBody.AddForce(Vector3.up * gravityIntensity, ForceMode.Acceleration);
    }

    private void HandleFallingAndLanding()
    {
        RaycastHit hit;
        Vector3 rayCastOrigin = transform.position;
        Vector3 targetPosition;
        rayCastOrigin.y = rayCastOrigin.y + rayCastHeightOffset;
        targetPosition = transform.position;

        if (!isGrounded && !isJumping && !playerManager.isInteracting)
        {
            animatorManager.PlayTargetAnimation("Falling", true);
            animatorManager.animator.SetBool("isUsingRootMotion", false);
            inAirTimer = inAirTimer + Time.deltaTime;
            playerRigidBody.AddForce(transform.forward * leapingVelocity);
            playerRigidBody.AddForce(-Vector3.up * fallingVelocity * inAirTimer);
        }
        if (Physics.SphereCast(rayCastOrigin, 0.2f, -Vector3.up, out hit, maxDistance, groundLayer))
        {
            if (!isGrounded)
            {
                if (hasJumpAttacked)
                {
                    isFreezingOnLanding = true;
                    landingFreezeTimer = landingFreezeDuration;
                }
                else if (!playerManager.isInteracting)
                {
                    animatorManager.PlayTargetAnimation("Land", true);
                }
            }
            Vector3 rayCastHitPoint = hit.point;
            targetPosition.y = rayCastHitPoint.y;
            inAirTimer = 0;
            isGrounded = true;
            hasJumpAttacked = false;
        }
        else
        {
            isGrounded = false;
        }

        if (isGrounded && !isJumping)
        {
            if (playerManager.isInteracting || inputManager.moveAmount > 0)
            {
                playerRigidBody.MovePosition(Vector3.Lerp(transform.position, targetPosition, Time.deltaTime / 0.1f));
            }
        }
    }

    public void HandleJump()
    {
        if (isGrounded)
        {
            animatorManager.animator.SetBool("isJumping", true);
            animatorManager.PlayTargetAnimation("Jump", false);

            float jumpingVelocity = Mathf.Sqrt(-2 * gravityIntensity * jumpHeight);
            Vector3 playerVelocity = moveDirection;
            playerVelocity.y = jumpingVelocity;
            playerRigidBody.linearVelocity = playerVelocity;
        }
    }

    public void HandleDodge()
    {
        if (playerManager.isInteracting) return;
        if (!isGrounded || playerRigidBody.linearVelocity.y > 0.1f) return;

        if (isSprinting)
        {
            rollDirection = cameraObject.forward * inputManager.verticalInput;
            rollDirection = rollDirection + cameraObject.right * inputManager.horizontalInput;
            rollDirection.y = 0;
            rollDirection.Normalize();

            if (rollDirection == Vector3.zero)
            {
                rollDirection = transform.forward;
            }

            transform.rotation = Quaternion.LookRotation(rollDirection);

            animatorManager.PlayTargetAnimation("Dodge_JumpDive", true, true, jumpDiveStartTime);
        }
        else
        {
            Vector3 facingDirection = cameraObject.forward;
            facingDirection.y = 0;
            facingDirection.Normalize();

            if (facingDirection == Vector3.zero)
            {
                facingDirection = transform.forward;
            }

            transform.rotation = Quaternion.LookRotation(facingDirection);

            string dodgeAnimation;
            if (Mathf.Abs(inputManager.verticalInput) >= Mathf.Abs(inputManager.horizontalInput))
            {
                dodgeAnimation = inputManager.verticalInput < 0 ? "Dodge_Backward" : "Dodge_Forward";
            }
            else
            {
                dodgeAnimation = inputManager.horizontalInput < 0 ? "Dodge_Left" : "Dodge_Right";
            }

            animatorManager.PlayTargetAnimation(dodgeAnimation, true, true);
        }

        isInvulnerable = true;
        invulnerabilityTimer = invulnerabilityDuration;
    }

    private void HandleDodgeInvulnerability()
    {
        if (!isInvulnerable) return;

        invulnerabilityTimer = invulnerabilityTimer - Time.deltaTime;
        if (invulnerabilityTimer <= 0)
        {
            isInvulnerable = false;
        }
    }

    public void HandleAttack()
    {
        if (isInvulnerable) return;

        bool isAirborne = !isGrounded || playerRigidBody.linearVelocity.y > 0.1f;
        if (isAirborne && comboStep == 0)
        {
            HandleJumpAttack();
            return;
        }

        if (playerManager.isInteracting && comboStep == 0) return;

        if (attackLockTimer > 0)
        {
            attackQueued = true;
            return;
        }

        PerformNextAttack();
    }

    private void HandleJumpAttack()
    {
        if (playerManager.isInteracting || hasJumpAttacked) return;

        hasJumpAttacked = true;
        animatorManager.PlayTargetAnimation("Sword_JumpAttack", true, false, jumpAttackStartTime);
        PlaySwingSound();
        PlaySlashVfx();

        pendingHitWindowDuration = jumpAttackHitWindowDuration;
        hitWindowDelayTimer = jumpAttackHitWindowStartDelay;
        hitWindowTimer = 0;
    }

    private void HandleLandingFreeze()
    {
        if (!isFreezingOnLanding) return;

        landingFreezeTimer = landingFreezeTimer - Time.deltaTime;
        if (landingFreezeTimer <= 0)
        {
            isFreezingOnLanding = false;
            animatorManager.PlayTargetAnimation("New State", false);
        }
    }

    private void PerformNextAttack()
    {
        comboStep = comboStep + 1;
        if (comboStep > maxComboSteps)
        {
            comboStep = 1;
        }

        animatorManager.PlayTargetAnimation("Sword_Attack" + comboStep, true, true);
        PlaySwingSound();
        PlaySlashVfx();

        comboResetTimer = comboResetTime;
        attackLockTimer = attackLockDurations[comboStep - 1];
        attackQueued = false;
        pendingHitWindowDuration = hitWindowDurations[comboStep - 1];
        hitWindowDelayTimer = hitWindowStartDelays[comboStep - 1];
        hitWindowTimer = 0;
    }

    private void PlaySwingSound()
    {
        if (weaponAudioSource == null || swingSounds.Length == 0) return;

        AudioClip clip = swingSounds[Random.Range(0, swingSounds.Length)];
        weaponAudioSource.PlayOneShot(clip);
    }

    private void PlaySlashVfx()
    {
        if (slashVfx == null) return;

        slashVfx.Play(true);
    }

    private void HandleAttackQueue()
    {
        if (attackLockTimer <= 0) return;

        attackLockTimer = attackLockTimer - Time.deltaTime;
        if (attackLockTimer <= 0)
        {
            attackLockTimer = 0;
            if (attackQueued)
            {
                PerformNextAttack();
            }
        }
    }

    private void HandleComboReset()
    {
        if (comboStep == 0) return;

        comboResetTimer = comboResetTimer - Time.deltaTime;
        if (comboResetTimer <= 0)
        {
            comboStep = 0;
        }
    }

    private void HandleAttackHitDetection()
    {
        if (weaponHitbox == null) return;

        if (hitWindowDelayTimer > 0)
        {
            hitWindowDelayTimer = hitWindowDelayTimer - Time.deltaTime;
            if (hitWindowDelayTimer <= 0)
            {
                hitWindowTimer = pendingHitWindowDuration;
                weaponHitbox.Activate(attackDamage);
            }
            return;
        }

        if (hitWindowTimer <= 0) return;

        hitWindowTimer = hitWindowTimer - Time.deltaTime;
        if (hitWindowTimer <= 0)
        {
            weaponHitbox.Deactivate();
        }
    }

    private void HandleCombatStance()
    {
        if (playerManager.isInteracting)
        {
            currentStance = StanceState.None;
            return;
        }

        StanceState desiredStance = StanceState.None;

        if (isSwordEquipped && inputManager.moveAmount <= 0 && isGrounded)
        {
            desiredStance = inputManager.defend_input ? StanceState.Defense : StanceState.Battle;
        }

        if (desiredStance == currentStance) return;

        currentStance = desiredStance;

        switch (currentStance)
        {
            case StanceState.Battle:
                animatorManager.PlayTargetAnimation("Sword_BattleStance", false);
                break;
            case StanceState.Defense:
                animatorManager.PlayTargetAnimation("Sword_DefenseStance", false);
                break;
            case StanceState.None:
                animatorManager.PlayTargetAnimation("New State", false);
                break;
        }
    }
}
