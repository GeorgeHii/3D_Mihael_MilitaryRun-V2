using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.PostProcessing;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI")]
    public Slider healthBar;

    [Header("Events")]
    public UnityEvent onDeath;

    [Header("Damage Settings")]
    [Tooltip("Vertical velocity magnitude required to start fall damage.")]
    public float fallDamageThreshold = 12f;
    [Tooltip("How much damage per unit above the threshold.")]
    public float fallDamageMultiplier = 2.5f;

    private float lastYVelocity;

    [Header("Post-Processing")]
    [Tooltip("Post-processing volume containing a Vignette (PPS v2).")]
    public PostProcessVolume postProcessVolume;
    private Vignette vignette;          // Cached Vignette

    [Range(0f, 1f)]
    [Tooltip("Start stronger vignette when health is below this ratio.")]
    public float lowHealthThreshold = 0.5f; // 50%

    private void Awake()
    {
        // Start at full health and sync UI
        currentHealth = maxHealth;
        UpdateUI();
    }

    private void Start()
    {
        // Cache Vignette from the Volume (safe if missing)
        if (postProcessVolume && postProcessVolume.profile)
            postProcessVolume.profile.TryGetSettings(out vignette);

        // Ensure initial FX reflect full health
        UpdateVignette();
    }

    private void Update()
    {
        // Fall damage check (uses Rigidbody vertical velocity)
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (IsGrounded() && Mathf.Abs(lastYVelocity) > fallDamageThreshold)
            {
                float dmg = (Mathf.Abs(lastYVelocity) - fallDamageThreshold) * fallDamageMultiplier;
                ApplyDamage(dmg);
            }
            lastYVelocity = rb.linearVelocity.y;
        }
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position + Vector3.up * 0.1f,
                               Vector3.down, out _, 0.25f, ~0, QueryTriggerInteraction.Ignore);
    }

    public void ApplyDamage(float amount)
    {
        if (currentHealth <= 0f || amount <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        UpdateUI();

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (currentHealth <= 0f || amount <= 0f) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (healthBar)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }
        UpdateVignette();
    }

    private void UpdateVignette()
    {
        if (vignette == null) return;

        float hp01 = maxHealth > 0f ? (currentHealth / maxHealth) : 0f;

        float target = 1f - hp01;
        if (hp01 > lowHealthThreshold)
            target *= 0.35f;

        vignette.intensity.value = target;
    }

    private void Die()
    {
        onDeath?.Invoke();

        if (vignette != null) vignette.intensity.value = 1f;

        StartCoroutine(ReloadAfter(2f));
    }

    private IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
