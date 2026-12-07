using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ThornyBushHazard : MonoBehaviour
{
    [Header("Slowdown")]
    [SerializeField] private float slowMultiplier = 0.7f;

    [Header("Damage Over Time")]
    [SerializeField] private int damagePerTick = 5;
    [SerializeField] private float tickInterval = 0.85f;
    [SerializeField] private bool damageOnEnter = true;

    [Header("Feedback (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip thornRustleClip;

    private float nextDamageTime;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Walking player = other.GetComponent<Walking>();
        if (player == null) return;

        player.SetHazardSlow(slowMultiplier);
        Debug.Log("Mary stepped into a thorny bush!");

        if (damageOnEnter)
        {
            ApplyThornTick(other.gameObject);
        }

        nextDamageTime = Time.time + tickInterval;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        Walking player = other.GetComponent<Walking>();
        if (player == null) return;

        if (Time.time >= nextDamageTime)
        {
            ApplyThornTick(other.gameObject);
            nextDamageTime = Time.time + tickInterval;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Walking player = other.GetComponent<Walking>();
        if (player == null) return;

        player.SetHazardSlow(1f);
        Debug.Log("Mary escaped the thorny bush!");
    }

    private void ApplyThornTick(GameObject playerObj)
    {
        if (audioSource != null && thornRustleClip != null)
        {
            audioSource.PlayOneShot(thornRustleClip);
        }

        PlayerHealth health = playerObj.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damagePerTick);
        }
    }
}