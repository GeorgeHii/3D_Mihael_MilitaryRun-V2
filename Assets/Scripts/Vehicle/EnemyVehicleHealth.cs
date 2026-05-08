using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class EnemyVehicleHealth : MonoBehaviour
{
    [Header("Hit Settings")]
    public int hitsToDestroy = 20;
    public int currentHits = 0;

    [Header("Explosion")]
    public GameObject explosionEffect;
    public Transform explosionPoint;
    public AudioClip explosionSound;
    public float explosionVolume = 1f;

    [Header("Burning / Destroyed Look")]
    [Tooltip("Particle effect that keeps burning after the explosion.")]
    public GameObject burningEffect;

    [Tooltip("How long after explosion before applying the burnt visual state.")]
    public float delayBeforeBurntLook = 0.2f;

    [Tooltip("How long the destroyed vehicle stays visible before disappearing.")]
    public float disappearDelay = 8f;

    [Tooltip("All renderers that should become black / burnt after explosion.")]
    public Renderer[] renderersToBurn;

    [Tooltip("Material used after destruction to make the vehicle look burnt.")]
    public Material burntMaterial;

    [Tooltip("Wheel visual objects that should disappear after explosion.")]
    public GameObject[] wheelVisualsToHide;

    [Header("After Destruction")]
    [Tooltip("Optional full visual root of the vehicle.")]
    public GameObject vehicleVisualRoot;

    [Tooltip("Colliders to disable immediately after destruction.")]
    public Collider[] collidersToDisable;

    [Tooltip("If true, hide full vehicle after disappearDelay.")]
    public bool hideVehicleAfterExplosion = true;

    [Header("Events")]
    public UnityEvent onDestroyed;

    private bool destroyed;

    public bool IsDestroyed => destroyed;

    [Header("Burnt Material Color")]
    public Color burntBaseMapColor = new Color(0.1098f, 0.1098f, 0.1098f, 1f); // #1C1C1C

    public void RegisterFrontHit()
    {
        if (destroyed) return;

        currentHits++;

        Debug.Log("Enemy Vehicle Hit: " + currentHits + "/" + hitsToDestroy);

        if (currentHits >= hitsToDestroy)
            DestroyVehicle();
    }

    private void DestroyVehicle()
    {
        if (destroyed) return;
        destroyed = true;

        StartCoroutine(DestroySequence());
    }

    private IEnumerator DestroySequence()
    {
        Vector3 fxPosition = explosionPoint != null ? explosionPoint.position : transform.position;

        // 1) Stop gameplay interaction immediately
        DisableColliders();

        // 2) Notify linked systems (like spawner) immediately
        onDestroyed?.Invoke();

        // 3) Instant explosion effect
        if (explosionEffect != null)
        {
            GameObject vfx = Instantiate(explosionEffect, fxPosition, Quaternion.identity);
            Destroy(vfx, 5f);
        }

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, fxPosition, explosionVolume);
        }

        // 4) Small delay so the explosion reads first
        yield return new WaitForSeconds(delayBeforeBurntLook);

        // 5) Turn vehicle into black / burnt version
        ApplyBurntLook();

        // 6) Hide wheels
        HideWheelVisuals();

        // 7) Start burning effect
        StartBurningEffect();

        // 8) Wait before removing the vehicle
        yield return new WaitForSeconds(disappearDelay);

        // 9) Hide whole vehicle visual
        if (hideVehicleAfterExplosion)
        {
            if (vehicleVisualRoot != null)
                vehicleVisualRoot.SetActive(false);
            else
                gameObject.SetActive(false);
        }

        Debug.Log("Enemy Vehicle Destroyed sequence finished.");
    }

    private void DisableColliders()
    {
        if (collidersToDisable == null) return;

        foreach (Collider col in collidersToDisable)
        {
            if (col != null)
                col.enabled = false;
        }
    }

    private void ApplyBurntLook()
    {
        Renderer[] targetRenderers = renderersToBurn;

        // If renderers are not manually assigned, get them from vehicleVisualRoot
        if ((targetRenderers == null || targetRenderers.Length == 0) && vehicleVisualRoot != null)
        {
            targetRenderers = vehicleVisualRoot.GetComponentsInChildren<Renderer>(true);
        }

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            Debug.LogWarning("No renderers found to apply burnt color.");
            return;
        }

        foreach (Renderer rend in targetRenderers)
        {
            if (rend == null) continue;

            Material[] mats = rend.materials;

            foreach (Material mat in mats)
            {
                if (mat == null) continue;

                // URP Lit Base Map color
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", burntBaseMapColor);
                }
                // Built-in / fallback color
                else if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", burntBaseMapColor);
                }
            }
        }

        Debug.Log("Enemy vehicle base map color changed to #1C1C1C.");
    }
    private void HideWheelVisuals()
    {
        if (wheelVisualsToHide == null) return;

        foreach (GameObject wheel in wheelVisualsToHide)
        {
            if (wheel != null)
                wheel.SetActive(false);
        }
    }

    private void StartBurningEffect()
    {
        if (burningEffect == null) return;

        burningEffect.SetActive(true);

        ParticleSystem[] systems = burningEffect.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in systems)
        {
            if (ps != null)
                ps.Play(true);
        }
    }
}