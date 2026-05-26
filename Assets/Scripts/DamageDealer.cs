using UnityEngine;

public class DamageDealer : MonoBehaviour
{
    [Header("Damage Settings")]
    public float damage = 15f;            // Damage dealt when hitting something
    public bool destroyOnHit = false;     // Usually true for projectiles (bullets), false for mines/barrels

    [Header("Destructible Settings")]
    public bool isDestructible = false;   // Enable this if the object itself can be destroyed (mine/barrel)
    public float maxHealth = 30f;
    private float currentHealth;
    private bool exploded;                // Prevent multiple explosions

    [Header("Explosion (Optional)")]
    public GameObject explosionEffect;    // Explosion VFX prefab
    public float explosionRadius = 5f;    // Radius of explosion damage
    public float explosionDamage = 20f;   // Damage caused by the explosion
    public AudioClip explosionSound;      // Explosion sound
    public float sfxVolume = 1f;

    private void Awake()
    {
        if (isDestructible)
            currentHealth = maxHealth;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (exploded) return;

        // Player
        var ph = other.GetComponentInParent<PlayerHealth>();
        // Truck
        var th = other.GetComponentInParent<TruckHealth>();

        // If a player or the truck touched the mine, trigger the explosion
        if (ph != null || th != null)
        {
            Explode();              // Plays VFX + SFX + AoE damage + destroys the mine
            return;
        }

        // If a destructible object is hit by something else (e.g., a projectile trigger)
        if (isDestructible)
        {
            ApplySelfDamage(damage);
            if (destroyOnHit) Destroy(gameObject); // For projectiles only
        }
    }

    // Important: Weapon.cs uses SendMessage("ApplyDamage"), so this method must exist
    public void ApplyDamage(float amount)
    {
        ApplySelfDamage(amount);
    }

    public void ApplySelfDamage(float amount)
    {
        if (!isDestructible || exploded) return;

        currentHealth -= amount;
        if (currentHealth <= 0f)
            Explode();
    }

    private void Explode()
    {
        if (exploded) return;
        exploded = true;

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            if (col != null)
                col.enabled = false;
        }

        if (explosionEffect)
        {
            GameObject vfx = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            vfx.SetActive(true);

            ParticleSystem[] particles = vfx.GetComponentsInChildren<ParticleSystem>(true);

            float longestDuration = 5f;

            foreach (ParticleSystem ps in particles)
            {
                if (ps == null) continue;

                ps.gameObject.SetActive(true);
                ps.Play(true);

                float duration = ps.main.duration + ps.main.startLifetime.constantMax;
                if (duration > longestDuration)
                    longestDuration = duration;
            }

            Destroy(vfx, longestDuration + 0.5f);
        }

        if (explosionSound)
            AudioSource.PlayClipAtPoint(explosionSound, transform.position, sfxVolume);

        var hits = Physics.OverlapSphere(transform.position, explosionRadius, ~0, QueryTriggerInteraction.Ignore);

        System.Collections.Generic.HashSet<int> damagedObjects = new System.Collections.Generic.HashSet<int>();

        foreach (var hit in hits)
        {
            var ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                int id = ph.GetInstanceID();
                if (damagedObjects.Add(id))
                    ph.ApplyDamage(explosionDamage);

                continue;
            }

            var th = hit.GetComponentInParent<TruckHealth>();
            if (th != null)
            {
                int id = th.GetInstanceID();
                if (damagedObjects.Add(id))
                    th.ApplyDamage(explosionDamage);

                continue;
            }
        }

        Destroy(gameObject);
    }
#if UNITY_EDITOR
    // Draw explosion radius gizmo in the editor for easier placement
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, 0, 0, 0.2f);
        Gizmos.DrawSphere(transform.position, explosionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
#endif
}
