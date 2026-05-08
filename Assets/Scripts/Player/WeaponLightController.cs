using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class WeaponLightController : MonoBehaviour
{
    [Header("Lights")]
    public Light[] weaponLights;               // One or many lights on this weapon
    [Range(0f, 10f)] public float onIntensity = 5f;
    [Range(0f, 10f)] public float offIntensity = 0f;
    public bool startOn = false;
    public AudioSource clickAudio;             // Optional SFX

    [Header("Smooth")]
    public float fadeSpeed = 20f;              // Smooth intensity change

    [Header("Input")]
#if ENABLE_INPUT_SYSTEM
    public InputActionReference toggleAction;  // Bind to L (for example)
#else
    public KeyCode toggleKey = KeyCode.L;
#endif

    bool isOn;
    float targetIntensity;

    void Awake()
    {
        isOn = startOn;
        targetIntensity = isOn ? onIntensity : offIntensity;
        ApplyInstant();
    }

    void OnEnable()
    {
#if ENABLE_INPUT_SYSTEM
        if (toggleAction != null)
        {
            toggleAction.action.started += OnToggle;
            toggleAction.action.Enable();
        }
#endif
    }

    void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        if (toggleAction != null)
        {
            toggleAction.action.started -= OnToggle;
            toggleAction.action.Disable();
        }
#endif
        // Optional: auto switch off when weapon gets disabled (on weapon swap)
        targetIntensity = offIntensity;
        ApplyInstant();
    }

    void Update()
    {
#if !ENABLE_INPUT_SYSTEM
        if (Input.GetKeyDown(toggleKey)) Toggle();
#endif
        if (weaponLights == null) return;
        foreach (var l in weaponLights)
            if (l) l.intensity = Mathf.MoveTowards(l.intensity, targetIntensity, fadeSpeed * Time.deltaTime);
    }

#if ENABLE_INPUT_SYSTEM
    void OnToggle(InputAction.CallbackContext ctx) => Toggle();
#endif

    public void Toggle()
    {
        isOn = !isOn;
        targetIntensity = isOn ? onIntensity : offIntensity;
        if (clickAudio) clickAudio.Play();
    }

    void ApplyInstant()
    {
        if (weaponLights == null) return;
        foreach (var l in weaponLights)
            if (l) l.intensity = targetIntensity;
    }
}
