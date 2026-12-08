using System.Collections;
using UnityEngine;

public class GargoyleHazard : MonoBehaviour
{
    private enum GargoyleState
    {
        Dormant,
        Stalking,
        Telegraph,
        Recovering
    }

    [Header("Detection & Stalking")]
    public float aggroRadius = 4.5f;
    public float petrifyRadius = 1.8f;
    public float stalkSpeed = 2.1f;
    public float stalkBurstDuration = 1.4f;
    public bool respectSneak = true;
    [Range(0.1f, 1f)] public float sneakRadiusMultiplier = 0.5f;

    [Header("Attack & Petrify")]
    public float windupTime = 0.5f;
    public float freezeDuration = 1.5f;
    public float recoverTime = 1.5f;

    [Header("Visuals")]
    public Color dormantTint = new Color(0.75f, 0.75f, 0.82f, 1f);
    public Color stalkingTint = Color.white;
    public Color windupTint = new Color(1f, 0.4f, 0.4f, 1f);
    public Color petrifiedTint = new Color(0.55f, 0.55f, 0.6f, 1f);

    private static bool isPetrified = false;
    private static Rigidbody2D frozenRb;

    private GargoyleState state = GargoyleState.Dormant;
    private float stateTimer = 0f;
    private Walking cachedWalking;
    private Rigidbody2D gargoyleRb;
    private SpriteRenderer gargoyleSprite;
    private Color gargoyleBaseColor;

    void Start()
    {
        cachedWalking = FindFirstObjectByType<Walking>();
        gargoyleRb = GetComponent<Rigidbody2D>();
        gargoyleSprite = GetComponentInChildren<SpriteRenderer>();
        if (gargoyleSprite != null) gargoyleBaseColor = gargoyleSprite.color;

        SetGargoyleColor(dormantTint);
    }

    void Update()
    {
        if (cachedWalking == null) return;

        switch (state)
        {
            case GargoyleState.Dormant:
                StopSelfMovement();
                if (!isPetrified && IsPlayerInRange(aggroRadius))
                {
                    state = GargoyleState.Stalking;
                    stateTimer = stalkBurstDuration;
                    SetGargoyleColor(stalkingTint);
                }
                break;

            case GargoyleState.Stalking:
                if (isPetrified || !IsPlayerInRange(aggroRadius))
                {
                    EnterRecovering();
                    break;
                }

                if (IsPlayerInRange(petrifyRadius))
                {
                    EnterTelegraph();
                    break;
                }

                MoveTowardPlayer();
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    EnterTelegraph();
                }
                break;

            case GargoyleState.Telegraph:
                StopSelfMovement();
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    StartCoroutine(ExecutePetrifyAndRecover());
                }
                break;

            case GargoyleState.Recovering:
                StopSelfMovement();
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = GargoyleState.Dormant;
                    SetGargoyleColor(dormantTint);
                }
                break;
        }
    }

    void LateUpdate()
    {
        if (isPetrified && frozenRb != null)
        {
            frozenRb.linearVelocity = Vector2.zero;
        }
    }

    bool IsPlayerInRange(float baseRadius)
    {
        float radius = baseRadius;
        if (respectSneak && cachedWalking.IsSneaking)
        {
            radius *= sneakRadiusMultiplier;
        }
        return Vector2.Distance(transform.position, cachedWalking.transform.position) <= radius;
    }

    void MoveTowardPlayer()
    {
        Vector2 currentPos = transform.position;
        Vector2 targetPos = cachedWalking.transform.position;
        Vector2 delta = targetPos - currentPos;
        if (delta.sqrMagnitude <= 0.0001f)
        {
            StopSelfMovement();
            return;
        }

        Vector2 dir = delta.normalized;
        if (gargoyleRb != null && gargoyleRb.bodyType != RigidbodyType2D.Static)
        {
            gargoyleRb.linearVelocity = dir * stalkSpeed;
        }
        else
        {
            transform.position = Vector2.MoveTowards(currentPos, targetPos, stalkSpeed * Time.deltaTime);
        }
    }

    void StopSelfMovement()
    {
        if (gargoyleRb != null && gargoyleRb.bodyType != RigidbodyType2D.Static)
        {
            gargoyleRb.linearVelocity = Vector2.zero;
        }
    }

    void EnterTelegraph()
    {
        StopSelfMovement();
        state = GargoyleState.Telegraph;
        stateTimer = windupTime;
        SetGargoyleColor(windupTint);
    }

    void EnterRecovering()
    {
        StopSelfMovement();
        state = GargoyleState.Recovering;
        stateTimer = recoverTime;
        SetGargoyleColor(dormantTint);
    }

    IEnumerator ExecutePetrifyAndRecover()
    {
        // Prevent Update from re-triggering mid-coroutine
        state = GargoyleState.Recovering;
        stateTimer = recoverTime;
        SetGargoyleColor(dormantTint);

        if (!isPetrified && IsPlayerInRange(petrifyRadius + 0.25f))
        {
            Rigidbody2D rb = cachedWalking.GetComponent<Rigidbody2D>();
            SpriteRenderer playerSprite = cachedWalking.GetComponentInChildren<SpriteRenderer>();
            Color playerBaseColor = playerSprite != null ? playerSprite.color : Color.white;

            isPetrified = true;
            frozenRb = rb;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (playerSprite != null) playerSprite.color = petrifiedTint;

            yield return new WaitForSeconds(freezeDuration);

            if (playerSprite != null) playerSprite.color = playerBaseColor;
            frozenRb = null;
            isPetrified = false;
        }
    }

    void SetGargoyleColor(Color tint)
    {
        if (gargoyleSprite != null)
        {
            gargoyleSprite.color = gargoyleBaseColor * tint;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.7f, 0.7f, 0.9f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, aggroRadius);

        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, petrifyRadius);
    }
}