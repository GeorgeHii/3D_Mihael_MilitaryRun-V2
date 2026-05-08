using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TruckLightsController : MonoBehaviour
{
    [Header("Lights")]
    public Light[] headlights;
    public float intensityOn = 2f;
    public float intensityOff = 0f;

    [Header("Emission (optional)")]
    public Renderer[] emissiveRenderers;
    public Color emissionColor = Color.white;
    public float emissionIntensity = 2f;

    [Header("Input")]
#if ENABLE_INPUT_SYSTEM
    public InputActionReference toggleAction;
#else
    public KeyCode toggleKey = KeyCode.H;
#endif

    [Header("Interaction Gate")]
    public Transform player;
    public float requiredDistance = 3f;
    public bool requireLineOfSight = true;
    public LayerMask losBlockMask = ~0;
    public Transform interactPivot;
    public bool requireDriver = false;
    public bool IsDriver = false; // This should be updated by your vehicle enter/exit system

    private bool isOn;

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
    }

    void Update()
    {
#if !ENABLE_INPUT_SYSTEM
        if (Input.GetKeyDown(toggleKey))
        {
            if (CanToggle())
                Toggle();
        }
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private void OnToggle(InputAction.CallbackContext ctx)
    {
        if (CanToggle())
            Toggle();
    }
#endif

    private void Toggle()
    {
        isOn = !isOn;
        UpdateLights();
    }

    private void UpdateLights()
    {
        // Update light intensity
        foreach (var light in headlights)
        {
            if (light != null)
                light.intensity = isOn ? intensityOn : intensityOff;
        }

        // Update emissive material
        if (emissiveRenderers != null && emissiveRenderers.Length > 0)
        {
            foreach (var rend in emissiveRenderers)
            {
                if (rend != null)
                {
                    Color finalColor = (isOn ? emissionColor : Color.black) * emissionIntensity;
                    rend.material.SetColor("_EmissionColor", finalColor);
                }
            }
        }
    }

    private bool CanToggle()
    {
        // ✅ If driver requirement is enabled and the player is the driver, always allow toggling
        if (requireDriver && IsDriver)
            return true;

        // Distance requirement
        if (player != null)
        {
            Transform pivot = interactPivot != null ? interactPivot : transform;
            float dist = Vector3.Distance(player.position, pivot.position);
            if (dist > requiredDistance)
                return false;

            // Line of sight requirement
            if (requireLineOfSight)
            {
                Vector3 eye = player.position + Vector3.up * 1.6f;
                Vector3 dir = pivot.position - eye;
                float len = dir.magnitude;

                if (Physics.Raycast(eye, dir.normalized, len, losBlockMask, QueryTriggerInteraction.Ignore))
                    return false;
            }
        }

        return true;
    }
}

