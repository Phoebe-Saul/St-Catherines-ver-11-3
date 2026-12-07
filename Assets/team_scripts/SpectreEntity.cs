using System.Collections;
using System.Reflection;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpectreEntity : MonoBehaviour
{
    [Header("Disposition")]
    [Tooltip("Check for friendly lingering spirits; uncheck for angry/hostile spectres")]
    public bool isFriendly = false;

    [Header("Phase & Haunting Timing")]
    [Tooltip("Min/Max seconds the spectre stays visible in the world")]
    public Vector2 visibleDurationRange = new Vector2(2.5f, 5f);
    [Tooltip("Min/Max seconds the spectre disappears between appearances")]
    public Vector2 hiddenDurationRange = new Vector2(2f, 5f);
    [Tooltip("Optional random drift/teleport radius around spawn point when reappearing")]
    public float roamRadius = 0f;

    [Header("Hostile Behavior (Against Mary)")]
    public float aggroRange = 4f;
    public float moveSpeed = 2f;
    public int contactDamage = 15;
    public float attackCooldown = 1.5f;

    private Vector3 originPosition;
    private Transform maryTarget;
    private SpriteRenderer spriteRenderer;
    private Collider2D col;
    private bool isManifested = true;
    private float nextAttackTime = 0f;

    private void Awake()
    {
        originPosition = transform.position;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Start()
    {
        GameObject maryObj = GameObject.FindGameObjectWithTag("Player");
        if (maryObj != null)
            maryTarget = maryObj.transform;

        StartCoroutine(PhaseCycleRoutine());
    }

    private void Update()
    {
        if (!isManifested || isFriendly || maryTarget == null) return;

        float dist = Vector2.Distance(transform.position, maryTarget.position);
        if (dist <= aggroRange)
        {
            Vector3 nextPos = Vector3.MoveTowards(
                transform.position,
                maryTarget.position,
                moveSpeed * Time.deltaTime
            );
            nextPos.z = transform.position.z;
            transform.position = nextPos;

            if (spriteRenderer != null && maryTarget.position.x != transform.position.x)
                spriteRenderer.flipX = maryTarget.position.x < transform.position.x;
        }
    }

    private IEnumerator PhaseCycleRoutine()
    {
        while (true)
        {
            SetManifested(true);
            float stayTime = Random.Range(visibleDurationRange.x, visibleDurationRange.y);
            yield return new WaitForSeconds(stayTime);

            SetManifested(false);
            float vanishTime = Random.Range(hiddenDurationRange.x, hiddenDurationRange.y);
            yield return new WaitForSeconds(vanishTime);

            if (roamRadius > 0f)
            {
                Vector2 offset = Random.insideUnitCircle * roamRadius;
                transform.position = new Vector3(
                    originPosition.x + offset.x,
                    originPosition.y + offset.y,
                    originPosition.z
                );
            }
        }
    }

    private void SetManifested(bool visible)
    {
        isManifested = visible;
        if (spriteRenderer != null) spriteRenderer.enabled = visible;
        if (col != null) col.enabled = visible;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isManifested || isFriendly) return;
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + attackCooldown;
        ApplyDamageToMary(other.gameObject, contactDamage);
    }

    private void ApplyDamageToMary(GameObject mary, int amount)
    {
        PlayerHealth health = mary.GetComponentInChildren<PlayerHealth>();
        if (health == null)
            health = mary.GetComponentInParent<PlayerHealth>();

        if (health != null)
        {
            health.currentHealth = Mathf.Max(0, health.currentHealth - amount);
            return;
        }

        // Fallback if another damage/health method is used on Mary
        MonoBehaviour[] scripts = mary.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour s in scripts)
        {
            if (s == null) continue;
            var method = s.GetType().GetMethod(
                "TakeDamage",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(int) },
                null
            );
            if (method != null)
            {
                method.Invoke(s, new object[] { amount });
                return;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (isFriendly) return;
        Gizmos.color = new Color(0.8f, 0.1f, 0.3f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, aggroRange);
    }
}