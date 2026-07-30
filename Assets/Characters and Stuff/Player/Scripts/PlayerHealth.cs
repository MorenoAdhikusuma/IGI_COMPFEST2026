using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public float currentHealth;
    public float flinchKnockbackForce = 6f;

    private PlayerLocomotion playerLocomotion;
    private HitFeedback hitFeedback;

    private void Awake()
    {
        currentHealth = maxHealth;
        playerLocomotion = GetComponent<PlayerLocomotion>();
        hitFeedback = GetComponent<HitFeedback>();
    }

    public void TakeDamage(float damage, Vector3 hitPoint)
    {
        if (playerLocomotion.isInvulnerable) return;

        currentHealth = currentHealth - damage;
        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        if (hitFeedback != null)
        {
            hitFeedback.PlayHitFeedback(hitPoint);
        }

        Vector3 knockbackDirection = transform.position - hitPoint;
        knockbackDirection.y = 0;
        knockbackDirection.Normalize();

        playerLocomotion.playerRigidBody.AddForce(knockbackDirection * flinchKnockbackForce, ForceMode.Impulse);
    }
}
