using System.Collections.Generic;
using UnityEngine;

public class WeaponHitbox : MonoBehaviour
{
    public LayerMask damageableLayer;
    private float attackDamage;
    private bool isActive;
    private List<Collider> hitTargetsThisSwing = new List<Collider>();

    public void Activate(float damage)
    {
        isActive = true;
        attackDamage = damage;
        hitTargetsThisSwing.Clear();
    }

    public void Deactivate()
    {
        isActive = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActive) return;
        if (((1 << other.gameObject.layer) & damageableLayer) == 0) return;
        if (hitTargetsThisSwing.Contains(other)) return;

        IDamageable damageable = other.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(attackDamage, transform.position);
            hitTargetsThisSwing.Add(other);
        }
    }
}
