using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TruckHealth : MonoBehaviour
{
    [Header("Truck Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("UI")]
    public Slider healthBar;

    public float Health01 => maxHealth <= 0 ? 0f : currentHealth / maxHealth;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;


    private void Start()
    {
        currentHealth = maxHealth;
        if (healthBar != null)
            healthBar.value = 1f;
    }

    public void ApplyDamage(float damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        if (healthBar != null)
            healthBar.value = currentHealth / maxHealth;

        if (currentHealth <= 0f)
        {
            DestroyTruck();
        }
    }

    void DestroyTruck()
    {
        Debug.Log("Truck Destroyed!");
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
        );
    }
}
