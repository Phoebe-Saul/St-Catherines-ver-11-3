using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HealthPowerUp : MonoBehaviour
{
    [Header("Heal Settings")]
    [Tooltip("Amount of currentHealth to restore when picked up")]
    public int healAmount = 25;
    [Tooltip("Destroy the power-up immediately on pickup")]
    public bool destroyOnPickup = true;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerHealth playerHealth = other.GetComponentInChildren<PlayerHealth>();
        if (playerHealth == null)
        {
            playerHealth = other.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning("HealthPowerUp: No PlayerHealth component found on Player.");
            return;
        }

        playerHealth.currentHealth += healAmount;

        if (destroyOnPickup)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}