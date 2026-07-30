using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class InputManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    PlayerControls playerControls;
    AnimatorManager animatorManager;
    PlayerLocomotion playerLocomotion;
    CameraManager cameraManager;

    public Vector2 movementInput;
    public Vector2 cameraInput;

    public float cameraInputX;
    public float cameraInputY;
    public float moveAmount;
    public float verticalInput;
    public float horizontalInput;

    [Header("Player Action Input")]
    public bool dodge_input;
    public bool shift_input;
    public bool jump_input;
    public bool attack_input;
    public bool defend_input;
    public bool lockOn_input;
    private void Awake()
    {
        animatorManager = GetComponent<AnimatorManager>();
        playerLocomotion = GetComponent<PlayerLocomotion>();
        cameraManager = FindObjectOfType<CameraManager>();
    }
    private void OnEnable()
    {
        if (playerControls == null)
        {
            playerControls = new PlayerControls();

            playerControls.PlayerMovement.Movement.performed += i => movementInput = i.ReadValue<Vector2>();
            playerControls.PlayerMovement.Camera.performed += i => cameraInput = i.ReadValue<Vector2>();

            playerControls.PlayerActions.Shift.performed += i => shift_input = true;
            playerControls.PlayerActions.Shift.canceled += i => shift_input = false;
            playerControls.PlayerActions.Dodge.performed += i => dodge_input = true;
            playerControls.PlayerActions.Jump.performed += i => jump_input = true;
            playerControls.PlayerActions.Attack.performed += i => attack_input = true;
            playerControls.PlayerActions.Defend.performed += i => defend_input = true;
            playerControls.PlayerActions.Defend.canceled += i => defend_input = false;
            playerControls.PlayerActions.LockOn.performed += i => lockOn_input = true;
        }

        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    public void HandleAllInput()
    {
        HandleMovementInput();
        HandleSprintingInput();
        HanldeJumpInput();
        HandleDodgeInput();
        HandleAttackInput();
        HandleLockOnInput();
    }
    private void HandleMovementInput()
    {
        verticalInput = movementInput.y;
        horizontalInput = movementInput.x;

        cameraInputY = cameraInput.y;
        cameraInputX = cameraInput.x;

        moveAmount = Mathf.Clamp01(Mathf.Abs(horizontalInput) + Mathf.Abs(verticalInput));
        animatorManager.UpdateAnimatorValues(0, moveAmount, playerLocomotion.isSprinting);
    }

    private void HandleSprintingInput()
    {
        if (shift_input && moveAmount > 0.5f)
        {
            playerLocomotion.isSprinting = true;
        }
        else
        {
            playerLocomotion.isSprinting = false;
        }
    }

    private void HanldeJumpInput()
    {
        if (jump_input)
        {
            jump_input = false;
            playerLocomotion.HandleJump();
        }
    }

    private void HandleDodgeInput()
    {
        if (dodge_input)
        {
            dodge_input = false;
            playerLocomotion.HandleDodge();

        }
    }

    private void HandleAttackInput()
    {
        if (attack_input)
        {
            attack_input = false;
            playerLocomotion.HandleAttack();
        }
    }

    private void HandleLockOnInput()
    {
        if (lockOn_input)
        {
            lockOn_input = false;
            cameraManager.HandleLockOnToggle();
        }
    }

}
