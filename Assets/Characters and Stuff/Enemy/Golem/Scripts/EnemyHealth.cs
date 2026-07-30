using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 50f;
    private float currentHealth;
    private EnemyController enemyController;
    private HitFeedback hitFeedback;

    private void Awake()
    {
        currentHealth = maxHealth;
        enemyController = GetComponent<EnemyController>();
        hitFeedback = GetComponent<HitFeedback>();
    }

    public void TakeDamage(float damage, Vector3 hitPoint)
    {
        if (enemyController.isDead) return;

        currentHealth = currentHealth - damage;

        if (hitFeedback != null)
        {
            hitFeedback.PlayHitFeedback(hitPoint);
        }

        if (currentHealth <= 0)
        {
            enemyController.Die();
        }
        else
        {
            enemyController.HandleFlinch(hitPoint);
        }
    }
}
