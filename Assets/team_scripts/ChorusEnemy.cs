using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChorusEnemy : MonoBehaviour
{
    [Header("Chorus Identity")]
    [SerializeField] private string enemyName = "Chorus";

    [Header("Line of Sight & Chasing")]
    [SerializeField] private float sightRange = 9f;
    [SerializeField] [Range(1f, 360f)] private float fieldOfViewAngle = 140f; // Set to 360 for full radial awareness
    [SerializeField] private float summonRange = 5f;
    [SerializeField] private float chaseSpeed = 2.4f;
    [SerializeField] private float loseSightGraceTime = 2f;
    [SerializeField] private LayerMask sightObstacleMask;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string lowCoverTag = "LowCover";
    [SerializeField] private bool ignorePlayerInSafeZone = true;
    [SerializeField] private bool logSightDebug = false;

    [Header("Sneak Detection")]
    [SerializeField] private float sneakSightRange = 4.5f;
    [SerializeField] [Range(1f, 360f)] private float sneakFieldOfViewAngle = 90f;
    [Tooltip("If false, sneaking only reduces sight before Chorus locks into an active chase (matching TownspersonAI).")]
    [SerializeField] private bool applySneakWhileChasing = false;

    [Header("Line of Sight Visual")]
    [Tooltip("Child cone sprite whose pivot is at the tip and whose local +X (right) points forward.")]
    [SerializeField] private Transform lineOfSightVisual;
    [SerializeField] private bool matchLengthToSightRange = true;
    [Tooltip("Unscaled world length (along local +X) of the cone sprite when localScale.x = 1.")]
    [SerializeField] private float baseVisualLength = 1f;
    [SerializeField] private bool matchWidthToFieldOfView = true;
    [Tooltip("Unscaled world width (along local +Y) of the cone sprite when localScale.y = 1.")]
    [SerializeField] private float baseVisualWidth = 1f;
    [SerializeField] private bool hideVisualWhenDisabled = true;

    [Header("Summon Pools")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private GameObject[] hazardPrefabs;

    [Header("Caps & Timing")]
    [SerializeField] private int maxActiveEnemies = 3;
    [SerializeField] private int maxActiveHazards = 3;
    [SerializeField] private float summonCooldown = 3.2f;
    [SerializeField] private float summonLifetime = 10f;
    [SerializeField] private bool summonBothWhenPossible = false;

    [Header("Directional Tile Placement")]
    [SerializeField] private float tileSize = 1f;
    [SerializeField] private float tilesInFrontOfPlayer = 2.5f;
    [SerializeField] private float lateralJitter = 0.35f;
    [SerializeField] private LayerMask spawnObstacleMask;
    [SerializeField] private float clearCheckRadius = 0.35f;

    [Header("Cleanup")]
    [SerializeField] private bool despawnAllOnDisable = false;

    private readonly List<GameObject> activeEnemies = new List<GameObject>();
    private readonly List<GameObject> activeHazards = new List<GameObject>();

    private Transform playerTransform;
    private Walking playerWalking;
    private Rigidbody2D rb;
    private Vector2 facingDirection = Vector2.down;
    private Vector2 playerFacingDir = Vector2.down;

    private bool hasSeenPlayer;
    private bool isEngaged;
    private float timeSinceLastSeen = Mathf.Infinity;
    private float summonTimer;
    private float nextDebugLogTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnValidate()
    {
        sightRange = Mathf.Max(0.1f, sightRange);
        sneakSightRange = Mathf.Max(0.1f, sneakSightRange);
        fieldOfViewAngle = Mathf.Clamp(fieldOfViewAngle, 1f, 360f);
        sneakFieldOfViewAngle = Mathf.Clamp(sneakFieldOfViewAngle, 1f, 360f);
        baseVisualLength = Mathf.Max(0.01f, baseVisualLength);
        baseVisualWidth = Mathf.Max(0.01f, baseVisualWidth);

        if (lineOfSightVisual != null && lineOfSightVisual.right.sqrMagnitude > 0.0001f)
        {
            facingDirection = ((Vector2)lineOfSightVisual.right).normalized;
        }

        UpdateLineOfSightVisual();
    }

    private void OnEnable()
    {
        hasSeenPlayer = false;
        isEngaged = false;
        timeSinceLastSeen = Mathf.Infinity;
        summonTimer = summonCooldown * 0.5f;
        FindPlayerIfNeeded();

        if (lineOfSightVisual != null)
        {
            lineOfSightVisual.gameObject.SetActive(true);
            if (lineOfSightVisual.right.sqrMagnitude > 0.0001f)
            {
                facingDirection = ((Vector2)lineOfSightVisual.right).normalized;
            }
        }

        UpdateLineOfSightVisual();
    }

    private void OnDisable()
    {
        if (hideVisualWhenDisabled && lineOfSightVisual != null)
        {
            lineOfSightVisual.gameObject.SetActive(false);
        }

        if (despawnAllOnDisable)
        {
            DespawnAllActive();
        }
    }

    private void Update()
    {
        FindPlayerIfNeeded();
        UpdateLineOfSightVisual();

        if (playerTransform == null)
        {
            LogDebugOnce($"[{enemyName}] No object found with tag '{playerTag}'.");
            return;
        }

        UpdatePlayerFacingDirection();
        UpdateSightState();
        UpdateLineOfSightVisual();

        isEngaged = hasSeenPlayer || timeSinceLastSeen <= loseSightGraceTime;
        if (!isEngaged)
        {
            StopMovement();
            return;
        }

        float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distToPlayer > summonRange)
        {
            MoveTowardPlayer();
        }
        else
        {
            StopMovement();
            FaceTarget(playerTransform.position);
        }

        UpdateLineOfSightVisual();

        summonTimer -= Time.deltaTime;
        if (summonTimer <= 0f && distToPlayer <= summonRange)
        {
            TryPerformSummon();
            summonTimer = summonCooldown;
        }
    }

    private bool IsPlayerSneakingActive()
    {
        if (playerWalking == null || !playerWalking.IsSneaking)
        {
            return false;
        }

        if (!applySneakWhileChasing && isEngaged)
        {
            return false;
        }

        return true;
    }

    private float GetActiveSightRange()
    {
        return IsPlayerSneakingActive() ? sneakSightRange : sightRange;
    }

    private float GetActiveFieldOfViewAngle()
    {
        return IsPlayerSneakingActive() ? sneakFieldOfViewAngle : fieldOfViewAngle;
    }

    private void UpdateLineOfSightVisual()
    {
        if (lineOfSightVisual == null) return;

        if (facingDirection.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(facingDirection.y, facingDirection.x) * Mathf.Rad2Deg;
            lineOfSightVisual.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        float activeRange = GetActiveSightRange();
        float activeFov = GetActiveFieldOfViewAngle();

        Vector3 scale = lineOfSightVisual.localScale;

        if (matchLengthToSightRange && baseVisualLength > 0.0001f)
        {
            scale.x = activeRange / baseVisualLength;
        }

        if (matchWidthToFieldOfView && baseVisualWidth > 0.0001f)
        {
            float clampedAngle = Mathf.Clamp(activeFov, 1f, 359f);
            float halfRad = clampedAngle * 0.5f * Mathf.Deg2Rad;
            float desiredWorldWidth = 2f * activeRange * Mathf.Tan(halfRad);
            scale.y = desiredWorldWidth / baseVisualWidth;
        }

        lineOfSightVisual.localScale = scale;
    }

    private void FindPlayerIfNeeded()
    {
        if (playerTransform != null && playerWalking != null) return;

        GameObject found = GameObject.FindGameObjectWithTag(playerTag);
        if (found != null)
        {
            playerTransform = found.transform;
            playerWalking = found.GetComponent<Walking>();
            if (playerWalking == null)
            {
                playerWalking = found.GetComponentInParent<Walking>();
            }
            if (playerWalking == null)
            {
                playerWalking = found.GetComponentInChildren<Walking>();
            }
        }
    }

    private void UpdateSightState()
    {
        if (ignorePlayerInSafeZone && SafeZone.IsPlayerSafe)
        {
            hasSeenPlayer = false;
            timeSinceLastSeen = Mathf.Infinity;
            LogDebugOnce($"[{enemyName}] Ignored because SafeZone.IsPlayerSafe is true.");
            return;
        }

        float activeRange = GetActiveSightRange();
        float activeFov = GetActiveFieldOfViewAngle();

        Vector2 toPlayer = (Vector2)(playerTransform.position - transform.position);
        float distance = toPlayer.magnitude;
        bool seesNow = false;

        if (distance <= activeRange && distance > 0.0001f)
        {
            Vector2 dirToPlayer = toPlayer / distance;
            float angleToPlayer = Vector2.Angle(facingDirection, dirToPlayer);
            bool withinCone = activeFov >= 359.9f || angleToPlayer <= activeFov * 0.5f;

            if (withinCone)
            {
                RaycastHit2D blockingHit = FindFirstBlockingObstacle(dirToPlayer, distance);
                bool blockedByWall = blockingHit.collider != null;
                Debug.DrawLine(transform.position, transform.position + (Vector3)(dirToPlayer * distance), blockedByWall ? Color.red : Color.green);

                if (!blockedByWall)
                {
                    seesNow = true;
                }
                else
                {
                    LogDebugOnce($"[{enemyName}] Raycast blocked by '{blockingHit.collider.name}' (layer {LayerMask.LayerToName(blockingHit.collider.gameObject.layer)}).");
                }
            }
            else
            {
                LogDebugOnce($"[{enemyName}] In range ({distance:F1}/{activeRange:F1}) but outside FOV: angle={angleToPlayer:F1} > {activeFov * 0.5f:F1}, facing={facingDirection}.");
            }
        }

        if (seesNow)
        {
            hasSeenPlayer = true;
            timeSinceLastSeen = 0f;
        }
        else
        {
            hasSeenPlayer = false;
            if (timeSinceLastSeen < Mathf.Infinity)
            {
                timeSinceLastSeen += Time.deltaTime;
            }
        }
    }

    private RaycastHit2D FindFirstBlockingObstacle(Vector2 dirToPlayer, float distance)
    {
        if (sightObstacleMask.value == 0)
        {
            return default;
        }

        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, dirToPlayer, distance, sightObstacleMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null) continue;

            if (col.transform == transform || col.transform.IsChildOf(transform) || transform.IsChildOf(col.transform))
            {
                continue;
            }

            if (playerTransform != null &&
                (col.transform == playerTransform || col.transform.IsChildOf(playerTransform) || playerTransform.IsChildOf(col.transform)))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(playerTag) && col.CompareTag(playerTag))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(lowCoverTag) && col.CompareTag(lowCoverTag))
            {
                continue;
            }

            return hits[i];
        }

        return default;
    }

    private void LogDebugOnce(string message)
    {
        if (!logSightDebug || Time.time < nextDebugLogTime) return;
        nextDebugLogTime = Time.time + 1f;
        Debug.Log(message);
    }

    private void UpdatePlayerFacingDirection()
    {
        if (playerTransform == null) return;

        Rigidbody2D playerRb = playerTransform.GetComponentInParent<Rigidbody2D>();
        if (playerRb != null && playerRb.linearVelocity.sqrMagnitude > 0.04f)
        {
            playerFacingDir = playerRb.linearVelocity.normalized;
            return;
        }

        Animator playerAnim = playerTransform.GetComponentInParent<Animator>();
        if (playerAnim != null)
        {
            Vector2 animDir = Vector2.zero;
            if (HasFloatParam(playerAnim, "MoveX") && HasFloatParam(playerAnim, "MoveY"))
            {
                animDir = new Vector2(playerAnim.GetFloat("MoveX"), playerAnim.GetFloat("MoveY"));
            }
            else if (HasFloatParam(playerAnim, "Horizontal") && HasFloatParam(playerAnim, "Vertical"))
            {
                animDir = new Vector2(playerAnim.GetFloat("Horizontal"), playerAnim.GetFloat("Vertical"));
            }

            if (animDir.sqrMagnitude > 0.01f)
            {
                playerFacingDir = animDir.normalized;
                return;
            }
        }

        if (playerTransform.up.sqrMagnitude > 0.01f)
        {
            playerFacingDir = ((Vector2)playerTransform.up).normalized;
        }
    }

    private static bool HasFloatParam(Animator anim, string paramName)
    {
        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Float && param.name == paramName)
            {
                return true;
            }
        }
        return false;
    }

    private void MoveTowardPlayer()
    {
        Vector2 direction = ((Vector2)(playerTransform.position - transform.position)).normalized;
        if (direction.sqrMagnitude > 0.0001f)
        {
            facingDirection = direction;
        }

        if (rb != null)
        {
            rb.linearVelocity = direction * chaseSpeed;
        }
        else
        {
            transform.position += (Vector3)(direction * chaseSpeed * Time.deltaTime);
        }
    }

    private void StopMovement()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void FaceTarget(Vector3 targetPos)
    {
        Vector2 dir = (Vector2)(targetPos - transform.position);
        if (dir.sqrMagnitude > 0.0001f)
        {
            facingDirection = dir.normalized;
        }
    }

    private void TryPerformSummon()
    {
        PruneList(activeEnemies);
        PruneList(activeHazards);

        bool canSummonEnemy = activeEnemies.Count < maxActiveEnemies && HasValidPrefab(enemyPrefabs);
        bool canSummonHazard = activeHazards.Count < maxActiveHazards && HasValidPrefab(hazardPrefabs);

        if (!canSummonEnemy && !canSummonHazard)
            return;

        if (summonBothWhenPossible)
        {
            if (canSummonEnemy)
                TrySummonOne(enemyPrefabs, activeEnemies, "enemy");
            if (canSummonHazard)
                TrySummonOne(hazardPrefabs, activeHazards, "hazard");
        }
        else
        {
            if (canSummonEnemy && canSummonHazard)
            {
                if (Random.value < 0.5f)
                    TrySummonOne(enemyPrefabs, activeEnemies, "enemy");
                else
                    TrySummonOne(hazardPrefabs, activeHazards, "hazard");
            }
            else if (canSummonEnemy)
            {
                TrySummonOne(enemyPrefabs, activeEnemies, "enemy");
            }
            else if (canSummonHazard)
            {
                TrySummonOne(hazardPrefabs, activeHazards, "hazard");
            }
        }
    }

    private void TrySummonOne(GameObject[] pool, List<GameObject> targetList, string categoryLabel)
    {
        GameObject chosenPrefab = PickRandomValidPrefab(pool);
        if (chosenPrefab == null) return;

        Vector3 spawnPos = CalculateAheadOfPlayerPosition();
        GameObject spawned = Instantiate(chosenPrefab, spawnPos, Quaternion.identity);

        targetList.Add(spawned);

        SummonedEntityLifetime lifetimeComp = spawned.GetComponent<SummonedEntityLifetime>();
        if (lifetimeComp == null)
        {
            lifetimeComp = spawned.AddComponent<SummonedEntityLifetime>();
        }

        lifetimeComp.Initialize(summonLifetime, obj => targetList.Remove(obj));
        Debug.Log($"[{enemyName}] Summoned {categoryLabel} '{chosenPrefab.name}' at {spawnPos} ({targetList.Count} active).");
    }

    private Vector3 CalculateAheadOfPlayerPosition()
    {
        Vector2 forward = playerFacingDir.sqrMagnitude > 0.001f ? playerFacingDir.normalized : Vector2.down;
        Vector2 right = new Vector2(forward.y, -forward.x);

        float forwardDistance = tilesInFrontOfPlayer * tileSize;

        for (int step = 0; step < 5; step++)
        {
            float adjustedDist = Mathf.Max(0.5f * tileSize, forwardDistance - step * 0.5f * tileSize);
            float sideOffset = Random.Range(-lateralJitter, lateralJitter) * tileSize;

            Vector2 candidate2D = (Vector2)playerTransform.position + (forward * adjustedDist) + (right * sideOffset);
            Vector3 candidate = new Vector3(candidate2D.x, candidate2D.y, transform.position.z);

            if (spawnObstacleMask.value == 0 || Physics2D.OverlapCircle(candidate, clearCheckRadius, spawnObstacleMask) == null)
            {
                return candidate;
            }
        }

        return new Vector3(playerTransform.position.x + forward.x * tileSize, playerTransform.position.y + forward.y * tileSize, transform.position.z);
    }

    private static GameObject PickRandomValidPrefab(GameObject[] pool)
    {
        if (pool == null || pool.Length == 0) return null;

        List<GameObject> valid = new List<GameObject>();
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null)
            {
                valid.Add(pool[i]);
            }
        }

        if (valid.Count == 0) return null;
        return valid[Random.Range(0, valid.Count)];
    }

    private static bool HasValidPrefab(GameObject[] pool)
    {
        if (pool == null) return false;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null) return true;
        }
        return false;
    }

    private static void PruneList(List<GameObject> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null)
            {
                list.RemoveAt(i);
            }
        }
    }

    public void DespawnAllActive()
    {
        PruneList(activeEnemies);
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            if (activeEnemies[i] != null && activeEnemies[i].TryGetComponent(out SummonedEntityLifetime life))
            {
                life.DespawnNow();
            }
            else if (activeEnemies[i] != null)
            {
                Destroy(activeEnemies[i]);
            }
        }
        activeEnemies.Clear();

        PruneList(activeHazards);
        for (int i = activeHazards.Count - 1; i >= 0; i--)
        {
            if (activeHazards[i] != null && activeHazards[i].TryGetComponent(out SummonedEntityLifetime life))
            {
                life.DespawnNow();
            }
            else if (activeHazards[i] != null)
            {
                Destroy(activeHazards[i]);
            }
        }
        activeHazards.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, summonRange);
    }
}