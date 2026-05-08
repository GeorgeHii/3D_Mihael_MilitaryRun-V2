using UnityEngine;

public class FirstAidPickup : MonoBehaviour
{
    public float healAmount = 30f;
    [Tooltip("If true, pickup is consumed even if player is full health.")]
    public bool consumeWhenFull = false;

    private void OnTriggerEnter(Collider other)
    {
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;

        // If player is full health, do nothing (or consume based on flag)
        if (ph.currentHealth >= ph.maxHealth)
        {
            if (consumeWhenFull)
                Destroy(gameObject); // optional behavior
            return;
        }

        // Heal and consume
        ph.Heal(healAmount);
        Destroy(gameObject);
    }
}
