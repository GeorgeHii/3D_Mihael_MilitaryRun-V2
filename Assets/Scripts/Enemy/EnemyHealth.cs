using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI; // For Slider
using System;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 60f;

    [Header("UI")]
    public Slider healthSlider; // Slider UI above the enemy

    [Header("Death")]
    public string deathStateName = "Die"; // Animator state to play on death
    public float destroyDelay = 10f;

    // Optional: notify listeners
    public event Action OnDeath;

    private float current;
    private Animator animator;
    private NavMeshAgent agent;
    private bool dead;

    public bool IsDead => dead;


    void Awake()
    {
        current = maxHealth;
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();

        // Initialize the health slider values
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = maxHealth;
        }
    }

    // Keep both names for compatibility with SendMessageUpwards
    public void ApplyDamage(float dmg) => TakeDamage(dmg);

    public void TakeDamage(float dmg)
    {
        if (dead) return;

        current -= Mathf.Abs(dmg);
        current = Mathf.Clamp(current, 0f, maxHealth); // Clamp to avoid negative values

        // Update the slider value
        if (healthSlider != null)
            healthSlider.value = current;

        if (current <= 0f) Die();
    }

    private void Die()
    {
        if (dead) return;
        dead = true;

        // Stop movement and AI immediately
        if (agent)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        // Play death animation if available
        if (animator && !string.IsNullOrEmpty(deathStateName))
            animator.CrossFade(deathStateName, 0.05f, 0);

        // Disable all colliders to prevent further interactions
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        // Hide health bar when dead
        if (healthSlider != null)
            healthSlider.gameObject.SetActive(false);

        // Notify listeners (e.g., AI, spawner)
        OnDeath?.Invoke();

        // Destroy the enemy after a delay to let animation play
        Destroy(gameObject, destroyDelay);
    }
}
