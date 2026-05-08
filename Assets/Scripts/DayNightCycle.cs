using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("Sun")]
    public Light sun;                       // Directional Light
    [Range(0.1f, 60f)] public float dayLengthMinutes = 10f;

    [Header("Lighting Curves")]
    [Tooltip("0..1 (time of day) → intensity")]
    public AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0, 0, 1, 0);
    [Tooltip("0..1 (time of day) → ambient color")]
    public Gradient ambientColor;

    [Header("Time")]
    [Range(0f, 1f)] public float startTime01 = 0.25f; // 0=sunrise, 0.5=noon by default (depends on curve)
    [SerializeField, Range(0f, 1f)] private float time01;

    void Reset()
    {
        sun = FindFirstObjectByType<Light>();
        if (ambientColor.colorKeys.Length == 0)
        {
            ambientColor = new Gradient
            {
                colorKeys = new[]
                {
                    new GradientColorKey(new Color(0.02f,0.04f,0.08f), 0f),    // night
                    new GradientColorKey(new Color(0.35f,0.35f,0.4f), 0.25f),  // dawn
                    new GradientColorKey(new Color(0.6f,0.6f,0.65f), 0.5f),    // noon
                    new GradientColorKey(new Color(0.35f,0.35f,0.4f), 0.75f),  // dusk
                    new GradientColorKey(new Color(0.02f,0.04f,0.08f), 1f),    // night
                }
            };
        }
        if (sunIntensity.length <= 1)
        {
            sunIntensity = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.22f, 0.4f),
                new Keyframe(0.5f, 1f),
                new Keyframe(0.78f, 0.4f),
                new Keyframe(1f, 0f)
            );
        }
    }

    void Start()
    {
        time01 = startTime01;
        if (RenderSettings.sun == null && sun != null)
            RenderSettings.sun = sun;
    }

    void Update()
    {
        if (sun == null) return;

        // Advance time
        float daySeconds = Mathf.Max(1f, dayLengthMinutes * 60f);
        time01 = (time01 + Time.deltaTime / daySeconds) % 1f;

        // Rotate sun: 0..1 → 0..360 around X (tilt 15° on Y to taste)
        float sunAngle = time01 * 360f - 90f; // -90 ≈ sunrise at time≈0.25
        sun.transform.rotation = Quaternion.Euler(sunAngle, 15f, 0f);

        // Intensity & ambient
        sun.intensity = sunIntensity.Evaluate(time01);
        RenderSettings.ambientLight = ambientColor.Evaluate(time01);

        // Optional: rotate skybox if using Procedural Skybox
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Rotation"))
            RenderSettings.skybox.SetFloat("_Rotation", Time.time * 0.2f);
    }
}
