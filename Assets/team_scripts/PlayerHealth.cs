
using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Respawn")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private float respawnDelay = 2f;
    [SerializeField] private GameObject respawnPanel;

    private Walking playerWalking;
    private Rigidbody2D rb;
    private bool isDead = false;

    // Tracks the bear trap Mary is currently caught in
    private BearTrapHazard activeBearTrap;

    void Start()
    {
        currentHealth = maxHealth;

        playerWalking = GetComponent<Walking>();
        rb = GetComponent<Rigidbody2D>();

        if (respawnPanel != null)
            respawnPanel.SetActive(false);
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log("Mary's health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    void Die()
    {
        if (isDead) return;

        isDead = true;

        Debug.Log("MARY DIED!");

        // Reset bear trap if Mary died inside one
        if (activeBearTrap != null)
        {
            activeBearTrap.ResetAfterDeath();
            activeBearTrap = null;
        }

        if (respawnPanel != null)
            respawnPanel.SetActive(true);

        // Respawn is handled by the UI button
    }

    // Called by BearTrapHazard when Mary gets caught
    public void RegisterBearTrap(BearTrapHazard trap)
    {
        activeBearTrap = trap;
    }

    // Called when Mary escapes or the trap resets
    public void UnregisterBearTrap(BearTrapHazard trap)
    {
        if (activeBearTrap == trap)
            activeBearTrap = null;
    }

    public void buttonrespawn()
    {
        if (!isDead) return;

        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        if (respawnPanel != null)
            respawnPanel.SetActive(false);

        if (playerWalking != null)
            playerWalking.enabled = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(respawnDelay);

        if (respawnPoint != null)
        {
            transform.position = respawnPoint.position;

            if (rb != null)
            {
                rb.position = respawnPoint.position;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }
        else
        {
            Debug.LogError("Respawn Point is not assigned!");
        }

        currentHealth = maxHealth;

        if (playerWalking != null)
            playerWalking.enabled = true;

        isDead = false;

        Debug.Log("Mary has respawned!");
    }
}
