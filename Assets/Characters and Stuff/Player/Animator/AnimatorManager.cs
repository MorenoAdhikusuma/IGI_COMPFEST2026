using System.Runtime.CompilerServices;
using UnityEngine;

public class AnimatorManager : MonoBehaviour
{
    public Animator animator;
    public float rootMotionAngleOffset;
    PlayerManager playerManager;
    PlayerLocomotion playerLocomotion;
    int horizontal;
    int vertical;

    private void Awake()
    {
        playerManager = GetComponent<PlayerManager>();
        animator = GetComponent<Animator>();
        playerLocomotion = GetComponent<PlayerLocomotion>();
        horizontal = Animator.StringToHash("Horizontal");
        vertical = Animator.StringToHash("Vertical");
    }

    public void PlayTargetAnimation(string targetAnimation, bool isInteracting, bool userRootMotion = false, float normalizedStartTime = 0f)
    {
        animator.SetBool("isInteracting", isInteracting);
        animator.SetBool("isUsingRootMotion", userRootMotion);
        animator.CrossFade(targetAnimation, 0.2f, -1, normalizedStartTime);
    }
    public void UpdateAnimatorValues(float horizontalMovement, float verticalMovement, bool isSprinting)
    {
        float snappedHorizontal;
        float snappedVertical;

        #region SnappedHorizontal
        if (horizontalMovement > 0 && horizontalMovement < 0.55f)
        {
            snappedHorizontal = 0.5f;
        }
        else if (horizontalMovement > 0.55f)
        {
            snappedHorizontal = 1;

        }
        else if (horizontalMovement < 0 && horizontalMovement > -0.55f)
        {
            snappedHorizontal = -0.5f;
        }
        else if (horizontalMovement < -0.55f)
        {
            snappedHorizontal = -1;
        }
        else
        {
            snappedHorizontal = 0;
        }
        #endregion

        #region Snapped Vertical
        if (verticalMovement > 0 && verticalMovement < 0.55f)
        {
            snappedVertical = 0.5f;
        }
        else if (verticalMovement > 0.55f)
        {
            snappedVertical = 1;

        }
        else if (verticalMovement < 0 && verticalMovement > -0.55f)
        {
            snappedVertical = -0.5f;
        }
        else if (verticalMovement < -0.55f)
        {
            snappedVertical = -1;
        }
        else
        {
            snappedVertical = 0;
        }
        #endregion

        if (isSprinting)
        {
            snappedVertical = 2;
        }

        animator.SetFloat(horizontal, snappedHorizontal, 0.1f, Time.deltaTime);
        animator.SetFloat(vertical, snappedVertical, 0.1f, Time.deltaTime);

    }

    private void OnAnimatorMove()
    {
        if (playerManager.isUsingRootMotion)
        {
            playerLocomotion.playerRigidBody.linearDamping = 0;
            Vector3 deltaPosition = animator.deltaPosition;
            deltaPosition.y = 0;
            deltaPosition = Quaternion.Euler(0, rootMotionAngleOffset, 0) * deltaPosition;
            Vector3 velocity = deltaPosition / Time.deltaTime;
            playerLocomotion.playerRigidBody.linearVelocity = velocity;

            float deltaYaw = animator.deltaRotation.eulerAngles.y;
            Quaternion yawOnlyDelta = Quaternion.Euler(0, deltaYaw, 0);
            playerLocomotion.playerRigidBody.MoveRotation(playerLocomotion.playerRigidBody.rotation * yawOnlyDelta);
        }
    }
}

