using System.Collections;
using UnityEngine;

public class SpinPlantHazard : MonoBehaviour
{
    [Header("Random Teleport Settings")]
    public float minTeleportRadius = 2.0f; // Closest distance from the plant
    public float maxTeleportRadius = 6.0f; // Farthest distance from the plant
    public float plantCooldown = 2.5f;     // Delay before this plant triggers again
    public LayerMask obstacleMask;         // Optional: walls/solid layers to avoid

    [Header("Visuals")]
    public float flashDuration = 0.35f;
    public Color sporeTint = new Color(0.75f, 0.3f, 1f, 1f);
    public float triggerRadius = 0.8f;

    private static bool isTeleporting = false;
    private float nextTriggerTime = 0f;
    private Transform cachedPlayer;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            cachedPlayer = playerObj.transform;
        }
        else
        {
            StepBackDodge dodge = FindFirstObjectByType<StepBackDodge>();
            if (dodge != null) cachedPlayer = dodge.transform;
        }
    }

    void Update()
    {
        if (isTeleporting || Time.time < nextTriggerTime || cachedPlayer == null)
            return;

        if (Vector2.Distance(transform.position, cachedPlayer.position) <= triggerRadius)
        {
            TriggerTeleport(cachedPlayer.gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isTeleporting || Time.time < nextTriggerTime) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<StepBackDodge>() != null)
        {
            TriggerTeleport(other.gameObject);
        }
    }

    void TriggerTeleport(GameObject playerObj)
    {
        nextTriggerTime = Time.time + plantCooldown;
        Transform targetRoot = GetPlayerRoot(playerObj);
        StartCoroutine(TeleportRoutine(targetRoot));
    }

    Transform GetPlayerRoot(GameObject hitObj)
    {
        StepBackDodge dodge = hitObj.GetComponentInParent<StepBackDodge>();
        if (dodge != null) return dodge.transform;

        Rigidbody2D rb = hitObj.GetComponentInParent<Rigidbody2D>();
        if (rb != null) return rb.transform;

        return hitObj.transform.root;
    }

    Vector2 FindRandomSpot(Vector2 origin)
    {
        for (int i = 0; i < 15; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minTeleportRadius, maxTeleportRadius);
            Vector2 candidate = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            if (obstacleMask.value == 0 || Physics2D.OverlapCircle(candidate, 0.3f, obstacleMask) == null)
            {
                return candidate;
            }
        }

        // Fallback if all sampled spots are blocked
        Vector2 fallbackDir = Random.insideUnitCircle.normalized;
        return origin + fallbackDir * minTeleportRadius;
    }

    IEnumerator TeleportRoutine(Transform playerRoot)
    {
        isTeleporting = true;

        SpriteRenderer playerSprite = playerRoot.GetComponentInChildren<SpriteRenderer>();
        Rigidbody2D rb = playerRoot.GetComponent<Rigidbody2D>();
        Color originalColor = playerSprite != null ? playerSprite.color : Color.white;

        if (playerSprite != null) playerSprite.color = sporeTint;

        Vector2 destination = FindRandomSpot(transform.position);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = destination;
        }
        playerRoot.position = new Vector3(destination.x, destination.y, playerRoot.position.z);

        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            if (playerSprite != null)
            {
                playerSprite.color = Color.Lerp(sporeTint, originalColor, elapsed / flashDuration);
            }
            yield return null;
        }

        if (playerSprite != null) playerSprite.color = originalColor;
        isTeleporting = false;
    }
}