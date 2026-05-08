using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HeliHealth : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 150f;
    public float currentHealth;

    [Header("Stall (invulnerable period)")]
    public float stallDuration = 25f;          // seconds without attacking
    public bool invulnerableDuringStall = true;

    [Header("VFX")]
    public ParticleSystem heavySmoke;          // big dark smoke while stalled
    public AudioSource damageAudio;            // optional hit sound
    public AudioSource stallStartAudio;        // optional start stall sfx
    public AudioSource stallEndAudio;          // optional end stall sfx

    [Header("UI (world-space health bar)")]
    public Slider healthBar;                   // optional
    public Canvas billboardCanvas;             // optional, world-space canvas above heli

    // Events for UI notice
    public event Action<float> OnStallStarted;       // arg: duration
    public event Action<float> OnStallTick;          // arg: remaining seconds
    public event Action OnStallEnded;

    // refs
    HeliChaseAndAttack ai;
    Camera mainCam;
    bool stalled;
    float stallEndTime;

    void Awake()
    {
        ai = GetComponent<HeliChaseAndAttack>();
        currentHealth = maxHealth;
        mainCam = Camera.main;
        UpdateHealthUI();
        if (heavySmoke) heavySmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Update()
    {
        // Billboard world-space canvas toward camera
        if (billboardCanvas && mainCam)
            billboardCanvas.transform.rotation = Quaternion.LookRotation(billboardCanvas.transform.position - mainCam.transform.position);

        // During stall, send ticking event
        if (stalled)
        {
            float remaining = Mathf.Max(0f, stallEndTime - Time.time);
            OnStallTick?.Invoke(remaining);

            if (Time.time >= stallEndTime)
                EndStall();
        }
    }

    /// Public damage API (compatible with SendMessageUpwards)
    public void ApplyDamage(float amount) => TakeDamage(amount);

    public void TakeDamage(float amount)
    {
        if (stalled && invulnerableDuringStall) return;

        currentHealth -= Mathf.Abs(amount);
        if (currentHealth <= 0f)
        {
            StartStall();
        }
        else
        {
            if (damageAudio) damageAudio.Play();
            UpdateHealthUI();
        }
    }

    void StartStall()
    {
        stalled = true;
        stallEndTime = Time.time + stallDuration;

        // Lock attack
        if (ai) ai.attackLocked = true;

        // Smoke ON
        if (heavySmoke) heavySmoke.Play(true);

        if (stallStartAudio) stallStartAudio.Play();

        // UI start
        OnStallStarted?.Invoke(stallDuration);

        // Optionally clamp health to zero during stall visual
        currentHealth = 0f;
        UpdateHealthUI();
    }

    void EndStall()
    {
        stalled = false;

        // Restore health to full and unlock attack
        currentHealth = maxHealth;
        if (ai) ai.attackLocked = false;

        // Smoke OFF
        if (heavySmoke) heavySmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (stallEndAudio) stallEndAudio.Play();

        UpdateHealthUI();
        OnStallEnded?.Invoke();
    }

    void UpdateHealthUI()
    {
        if (healthBar)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }
    }
}
