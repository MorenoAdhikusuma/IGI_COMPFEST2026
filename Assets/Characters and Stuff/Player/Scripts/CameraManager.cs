
using Unity.Cinemachine;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }

    InputManager inputManager;
    public Transform targetTransform; // The object the camera will follow
    public Transform cameraPivot;
    public LayerMask collisionLayers;
    public float cameraCollisionOffset = 0.2f;
    public float minimumCollisionOffset = 0.2f;
    public Transform cameraTransform;
    private float defaultPosition;
    private Vector3 cameraFollowVelocity = Vector3.zero;
    private Vector3 cameraVectorPosition;
    public float cameraCollisionRadius = 2;
    public float cameraFollowSpeed = 0.08f;

    public float cameraLookSpeed = 2;
    public float cameraPivotSpeed = 2;

    public float minimumPivotAngle = -35;
    public float maximumPivotAngle = 35;

    public float lookAngle; // Camera Look Up and Down
    public float pivotAngle; // Camera Look Left and Right

    [Header("Camera Shake")]
    public float defaultShakeDuration = 0.15f;
    public float defaultShakeMagnitude = 0.15f;
    private float shakeTimer;
    private float shakeDurationTotal;
    private float shakeMagnitude;

    [Header("Lock-On")]
    public float lockOnRange = 15f;
    public float lockOnBreakRange = 20f;
    public float lockOnTurnSpeed = 8f;
    public Transform lockOnTarget;
    private bool isLockedOn;

    private void Awake()
    {
        Instance = this;
        inputManager = FindObjectOfType<InputManager>();
        targetTransform = FindObjectOfType<PlayerManager>().transform;
        cameraTransform = Camera.main.transform;
        defaultPosition = cameraTransform.localPosition.z;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    public void HandleAllCameraMovement()
    {
        FollowTarget();
        HandleLockOnValidation();
        RotateCamera();
        HandleCameraCollisions();
        HandleCameraShake();
    }

    public void HandleLockOnToggle()
    {
        if (isLockedOn)
        {
            ClearLockOn();
            return;
        }

        Transform nearestEnemy = FindNearestEnemy();
        if (nearestEnemy == null) return;

        lockOnTarget = nearestEnemy;
        isLockedOn = true;
    }

    private Transform FindNearestEnemy()
    {
        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        Transform nearest = null;
        float nearestDistance = lockOnRange;

        foreach (EnemyController enemy in enemies)
        {
            if (enemy.isDead) continue;

            float distance = Vector3.Distance(targetTransform.position, enemy.transform.position);
            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = enemy.transform;
            }
        }

        return nearest;
    }

    private void HandleLockOnValidation()
    {
        if (!isLockedOn) return;

        if (lockOnTarget == null || !IsLockOnTargetValid())
        {
            ClearLockOn();
        }
    }

    private bool IsLockOnTargetValid()
    {
        EnemyController enemyController = lockOnTarget.GetComponent<EnemyController>();
        if (enemyController != null && enemyController.isDead) return false;

        float distance = Vector3.Distance(targetTransform.position, lockOnTarget.position);
        return distance <= lockOnBreakRange;
    }

    private void ClearLockOn()
    {
        isLockedOn = false;
        lockOnTarget = null;
    }

    public static void Shake()
    {
        if (Instance == null) return;
        Instance.TriggerShake(Instance.defaultShakeDuration, Instance.defaultShakeMagnitude);
    }

    public static void Shake(float duration, float magnitude)
    {
        if (Instance == null) return;
        Instance.TriggerShake(duration, magnitude);
    }

    private void TriggerShake(float duration, float magnitude)
    {
        shakeTimer = duration;
        shakeDurationTotal = duration;
        shakeMagnitude = magnitude;
    }

    private void HandleCameraShake()
    {
        if (shakeTimer <= 0) return;

        shakeTimer = shakeTimer - Time.deltaTime;
        float currentMagnitude = shakeMagnitude * Mathf.Clamp01(shakeTimer / shakeDurationTotal);
        Vector3 shakeOffset = Random.insideUnitSphere * currentMagnitude;
        cameraTransform.localPosition = cameraTransform.localPosition + shakeOffset;
    }
    private void FollowTarget()
    {
        Vector3 targetPosition = Vector3.SmoothDamp(transform.position, targetTransform.position, ref cameraFollowVelocity, cameraFollowSpeed);

        transform.position = targetPosition;
    }

    private void RotateCamera()
    {
        Vector3 rotation;

        if (isLockedOn && lockOnTarget != null)
        {
            Vector3 direction = lockOnTarget.position - cameraPivot.position;
            direction.Normalize();
            Vector3 targetEuler = Quaternion.LookRotation(direction).eulerAngles;

            float targetPitch = targetEuler.x;
            if (targetPitch > 180)
            {
                targetPitch = targetPitch - 360;
            }
            targetPitch = Mathf.Clamp(targetPitch, minimumPivotAngle, maximumPivotAngle);

            lookAngle = Mathf.LerpAngle(lookAngle, targetEuler.y, lockOnTurnSpeed * Time.deltaTime);
            pivotAngle = Mathf.Lerp(pivotAngle, targetPitch, lockOnTurnSpeed * Time.deltaTime);
        }
        else
        {
            lookAngle = lookAngle + (inputManager.cameraInputX * cameraLookSpeed);
            pivotAngle = pivotAngle - (inputManager.cameraInputY * cameraPivotSpeed);
            pivotAngle = Mathf.Clamp(pivotAngle, minimumPivotAngle, maximumPivotAngle);
        }

        rotation = Vector3.zero;
        rotation.y = lookAngle;
        Quaternion targetRotation = Quaternion.Euler(rotation);
        transform.rotation = targetRotation;

        rotation = Vector3.zero;
        rotation.x = pivotAngle;
        targetRotation = Quaternion.Euler(rotation);
        cameraPivot.localRotation = targetRotation;
    }

    private void HandleCameraCollisions()
    {
        float targetPosition = defaultPosition;
        RaycastHit hit;
        Vector3 direction = cameraTransform.position - cameraPivot.position;
        direction.Normalize();

        if (Physics.SphereCast(cameraPivot.transform.position, cameraCollisionRadius, direction, out hit, Mathf.Abs(targetPosition), collisionLayers))
        {
            float distance = Vector3.Distance(cameraPivot.position, hit.point);
            targetPosition = targetPosition - (distance - cameraCollisionOffset);
        }

        if (Mathf.Abs(targetPosition) < minimumCollisionOffset)
        {
            targetPosition = targetPosition - minimumCollisionOffset;
        }
        cameraVectorPosition.z = Mathf.Lerp(cameraTransform.localPosition.z, targetPosition, 0.2f);
        cameraTransform.localPosition = cameraVectorPosition;
    }
}
