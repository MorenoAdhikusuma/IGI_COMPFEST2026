using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class EnemyController : MonoBehaviour
{
    private enum EnemyState { Idle, Chase, Attack, Flinch, Dead }

    Animator animator;
    NavMeshAgent agent;
    Transform player;

    [Header("Detection")]
    public float detectionRange = 10f;
    public float attackRange = 4f;
    public float rotationSpeed = 10f;

    [Header("Attack")]
    public Transform hitPoint;
    public float hitDetectionRadius = 1f;
    public LayerMask playerLayer;
    public float attackDamage = 10f;
    public float attackDuration = 1.2f;
    public float attackCooldown = 1.5f;
    public float hitWindowDuration = 0.3f;
    private float attackTimer;
    private float attackCooldownTimer;
    private float hitWindowTimer;
    private bool hasHitThisAttack;

    [Header("Flinch")]
    public float flinchDuration = 0.45f;
    public float knockbackForce = 14f;
    public float recoilTiltAngle = 15f;
    private float flinchTimer;
    private Vector3 knockbackDirection;
    private Quaternion uprightRotation;
    private Quaternion recoilRotation;

    [Header("Death")]
    public float destroyDelay = 3f;

    public bool isDead;
    private EnemyState currentState = EnemyState.Idle;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private void Start()
    {
        animator.CrossFade("Idle", 0.2f);
    }

    private void Update()
    {
        if (isDead || player == null) return;

        if (attackCooldownTimer > 0)
        {
            attackCooldownTimer = attackCooldownTimer - Time.deltaTime;
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdleState();
                break;
            case EnemyState.Chase:
                HandleChaseState();
                break;
            case EnemyState.Attack:
                HandleAttackState();
                break;
            case EnemyState.Flinch:
                HandleFlinchState();
                break;
        }
    }

    private float DistanceToPlayer()
    {
        return Vector3.Distance(transform.position, player.position);
    }

    private void HandleIdleState()
    {
        if (DistanceToPlayer() <= detectionRange)
        {
            EnterChase();
        }
    }

    private void EnterChase()
    {
        currentState = EnemyState.Chase;
        agent.isStopped = false;
        animator.CrossFade("Run", 0.2f);
    }

    private void HandleChaseState()
    {
        float distance = DistanceToPlayer();

        if (distance <= attackRange)
        {
            if (attackCooldownTimer <= 0)
            {
                EnterAttack();
                return;
            }

            if (!agent.isStopped)
            {
                agent.isStopped = true;
                animator.CrossFade("Idle", 0.2f);
            }
            FacePlayer();
            return;
        }

        if (distance > detectionRange)
        {
            EnterIdle();
            return;
        }

        if (agent.isStopped)
        {
            agent.isStopped = false;
            animator.CrossFade("Run", 0.2f);
        }
        agent.SetDestination(player.position);
    }

    private void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0;
        if (direction == Vector3.zero) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void EnterIdle()
    {
        currentState = EnemyState.Idle;
        agent.isStopped = true;
        animator.CrossFade("Idle", 0.2f);
    }

    private void EnterAttack()
    {
        currentState = EnemyState.Attack;
        agent.isStopped = true;
        attackTimer = attackDuration;
        hitWindowTimer = hitWindowDuration;
        hasHitThisAttack = false;
        animator.CrossFade("Punch", 0.2f);
    }

    private void HandleAttackState()
    {
        FacePlayer();

        if (hitWindowTimer > 0)
        {
            hitWindowTimer = hitWindowTimer - Time.deltaTime;
            HandleAttackHitDetection();
        }

        attackTimer = attackTimer - Time.deltaTime;
        if (attackTimer <= 0)
        {
            attackCooldownTimer = attackCooldown;
            if (DistanceToPlayer() <= detectionRange)
            {
                EnterChase();
            }
            else
            {
                EnterIdle();
            }
        }
    }

    private void HandleAttackHitDetection()
    {
        if (hasHitThisAttack || hitPoint == null) return;

        Collider[] hits = Physics.OverlapSphere(hitPoint.position, hitDetectionRadius, playerLayer);
        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(attackDamage, hitPoint.position);
                hasHitThisAttack = true;
                break;
            }
        }
    }

    public void HandleFlinch(Vector3 fromPoint)
    {
        if (currentState == EnemyState.Dead) return;

        currentState = EnemyState.Flinch;
        agent.isStopped = true;
        agent.updateRotation = false;
        flinchTimer = flinchDuration;

        knockbackDirection = transform.position - fromPoint;
        knockbackDirection.y = 0;
        knockbackDirection.Normalize();

        uprightRotation = transform.rotation;
        Vector3 tiltAxis = Vector3.Cross(Vector3.up, knockbackDirection);
        recoilRotation = Quaternion.AngleAxis(recoilTiltAngle, tiltAxis) * uprightRotation;

        animator.CrossFade("Idle", 0.1f);
    }

    private void HandleFlinchState()
    {
        float knockbackEase = flinchTimer / flinchDuration;
        agent.Move(knockbackDirection * knockbackForce * knockbackEase * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(uprightRotation, recoilRotation, knockbackEase);

        flinchTimer = flinchTimer - Time.deltaTime;
        if (flinchTimer <= 0)
        {
            transform.rotation = uprightRotation;
            agent.updateRotation = true;

            if (DistanceToPlayer() <= detectionRange)
            {
                EnterChase();
            }
            else
            {
                EnterIdle();
            }
        }
    }

    public void Die()
    {
        isDead = true;
        currentState = EnemyState.Dead;
        agent.isStopped = true;
        agent.enabled = false;
        GetComponent<Collider>().enabled = false;
        animator.CrossFade("Dying", 0.2f);
        Destroy(gameObject, destroyDelay);
    }
}
