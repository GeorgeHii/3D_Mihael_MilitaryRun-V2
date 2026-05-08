using UnityEngine;

[RequireComponent(typeof(TruckHealth))]
public class TruckSmokeController : MonoBehaviour
{
    [Header("Smoke Particle Systems")]
    public ParticleSystem[] smokeParticles;

    [Header("Health Thresholds")]
    [Range(0f, 1f)] public float smokeStartHealthPercent = 0.50f;
    [Range(0f, 1f)] public float heavySmokeHealthPercent = 0.25f;

    [Header("Emission")]
    public float lightSmokeRate = 5f;
    public float heavySmokeRate = 35f;

    [Header("Visual")]
    public float lightStartSize = 1f;
    public float heavyStartSize = 3f;

    public float lightStartSpeed = 1f;
    public float heavyStartSpeed = 3f;

    public Color lightSmokeColor = new Color(0.45f, 0.45f, 0.45f, 0.35f);
    public Color heavySmokeColor = new Color(0.05f, 0.05f, 0.05f, 0.9f);

    [Header("Smooth Fade")]
    public float fadeInSpeed = 2.5f;
    public float fadeOutSpeed = 2f;

    private TruckHealth truckHealth;

    private float currentRate;
    private float currentSize;
    private float currentSpeed;
    private Color currentColor;

    private void Awake()
    {
        truckHealth = GetComponent<TruckHealth>();

        currentRate = 0f;
        currentSize = lightStartSize;
        currentSpeed = lightStartSpeed;
        currentColor = lightSmokeColor;
        currentColor.a = 0f;
    }

    private void Start()
    {
        ForceSmokeOffAtStart();
    }

    private void Update()
    {
        if (truckHealth == null || smokeParticles == null || smokeParticles.Length == 0)
            return;

        float health01 = truckHealth.Health01;

        float smokeAmount = 0f;

        if (health01 < smokeStartHealthPercent)
        {
            smokeAmount = 1f - Mathf.InverseLerp(
                heavySmokeHealthPercent,
                smokeStartHealthPercent,
                health01
            );
        }

        smokeAmount = Mathf.Clamp01(smokeAmount);

        float targetRate = Mathf.Lerp(0f, heavySmokeRate, smokeAmount);
        float targetSize = Mathf.Lerp(lightStartSize, heavyStartSize, smokeAmount);
        float targetSpeed = Mathf.Lerp(lightStartSpeed, heavyStartSpeed, smokeAmount);
        Color targetColor = Color.Lerp(lightSmokeColor, heavySmokeColor, smokeAmount);

        if (smokeAmount <= 0.01f)
        {
            targetRate = 0f;
            targetColor.a = 0f;
        }

        float fadeSpeed = targetRate > currentRate ? fadeInSpeed : fadeOutSpeed;

        currentRate = Mathf.Lerp(currentRate, targetRate, Time.deltaTime * fadeSpeed);
        currentSize = Mathf.Lerp(currentSize, targetSize, Time.deltaTime * fadeSpeed);
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * fadeSpeed);
        currentColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * fadeSpeed);

        ApplySmoke();

        if (currentRate > 0.05f)
        {
            PlaySmokeIfNeeded();
        }
        else
        {
            StopSmokeIfNeeded();
        }
    }

    private void ForceSmokeOffAtStart()
    {
        if (smokeParticles == null) return;

        foreach (ParticleSystem ps in smokeParticles)
        {
            if (ps == null) continue;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var main = ps.main;
            main.loop = true;
            main.prewarm = false;
            main.startColor = currentColor;
            main.startSize = currentSize;
            main.startSpeed = currentSpeed;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Clear(true);
        }
    }

    private void ApplySmoke()
    {
        foreach (ParticleSystem ps in smokeParticles)
        {
            if (ps == null) continue;

            var emission = ps.emission;
            emission.rateOverTime = currentRate;

            var main = ps.main;
            main.startColor = currentColor;
            main.startSize = currentSize;
            main.startSpeed = currentSpeed;
        }
    }

    private void PlaySmokeIfNeeded()
    {
        foreach (ParticleSystem ps in smokeParticles)
        {
            if (ps == null) continue;

            if (!ps.isPlaying)
                ps.Play(true);
        }
    }

    private void StopSmokeIfNeeded()
    {
        foreach (ParticleSystem ps in smokeParticles)
        {
            if (ps == null) continue;

            if (ps.isPlaying)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ps.Clear(true);
        }
    }
}