using UnityEngine;

public class EnemyVehicleFrontHitbox : MonoBehaviour
{
    [Header("References")]
    public EnemyVehicleHealth vehicleHealth;

    private int lastHitFrame = -1;

    private void Awake()
    {
        if (vehicleHealth == null)
            vehicleHealth = GetComponentInParent<EnemyVehicleHealth>();
    }

    public void ApplyDamage(float damage)
    {
        RegisterHit();
    }

    public void TakeDamage(float damage)
    {
        RegisterHit();
    }

    private void RegisterHit()
    {
        if (vehicleHealth == null) return;

        // Prevent ApplyDamage + TakeDamage from counting as two hits in the same frame
        if (lastHitFrame == Time.frameCount) return;

        lastHitFrame = Time.frameCount;
        vehicleHealth.RegisterFrontHit();
    }
}