using UnityEngine;
using System.Collections;

public class DogAI : MonoBehaviour
{
    public enum DogState
    {
        Patrol,
        Chase,
        Windup,
        Pounce,
        Recovery
    }

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;
    private Walking playerWalking;

    [Header("Patrol")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float waypointDistance = 0.15f;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 6f;
    [SerializeField] private float sneakingDetectionRadius = 2f;
    [SerializeField] private Transform detectionVisual;

    [Header("Chase")]
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private float pounceDistance = 2f;

    [Header("Pounce")]
    [SerializeField] private float windupTime = 0.5f;
    [SerializeField] private float pounceSpeed = 8f;
    [SerializeField] private float pounceDuration = 0.25f;
    [SerializeField] private float recoveryTime = 0.8f;
    [SerializeField] private float catchDistance = 0.5f;

    private DogState currentState = DogState.Patrol;
    private int currentWaypoint;
    private float stateTimer;
    private Vector2 moveDir;
    private Vector2 lastMoveDir = Vector2.down;
    private Vector2 pounceDirection;
    private bool wasMoving;
    private bool hasCaughtPlayer;
    private bool isEngagedWithPlayer;

    void Start()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        if (player != null)
        {
            playerWalking = player.GetComponent<Walking>();
        }

        if (animator != null)
        {
            animator.SetFloat("LastInputX", lastMoveDir.x);
            animator.SetFloat("LastInputY", lastMoveDir.y);
            animator.SetFloat("InputX", 0f);
            animator.SetFloat("InputY", 0f);
            animator.SetBool("isWalking", false);
            animator.SetBool("isPouncing", false);
        }
    }

    void Update()
    {
        UpdateDetectionVisual();

        if (rb == null || player == null || playerWalking == null)
        {
            StopMovement();
            return;
        }

        if (PauseController.IsGamePaused || MenuController.IsMenuOpen)
        {
            StopMovement();
            return;
        }

        // Dogs still patrol when player is in safe zone
        if (SafeZone.IsPlayerSafe)
        {
            isEngagedWithPlayer = false;
            currentState = DogState.Patrol;
            stateTimer = 0f;
        }

        if (hasCaughtPlayer)
        {
            StopMovement();
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        // Once engaged, keep full detectionRadius until Mary actually leaves it
        bool useSneakRadius = playerWalking.IsSneaking && !isEngagedWithPlayer;
        float currentRadius = useSneakRadius ? sneakingDetectionRadius : detectionRadius;
        bool playerDetected = !SafeZone.IsPlayerSafe && distance <= currentRadius;

        if (playerDetected)
        {
            isEngagedWithPlayer = true;
        }
        else if (distance > detectionRadius)
        {
            isEngagedWithPlayer = false;
        }

        switch (currentState)
        {
            case DogState.Patrol:
                if (playerDetected)
                {
                    currentState = DogState.Chase;
                }
                break;

            case DogState.Chase:
                if (!playerDetected)
                {
                    currentState = DogState.Patrol;
                }
                else if (distance <= pounceDistance)
                {
                    currentState = DogState.Windup;
                    stateTimer = windupTime;
                }
                break;

            case DogState.Windup:
                if (!playerDetected)
                {
                    currentState = DogState.Patrol;
                }
                else
                {
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        Vector2 toTarget = (Vector2)player.position - rb.position;
                        pounceDirection = toTarget.sqrMagnitude > 0.0001f
                            ? toTarget.normalized
                            : lastMoveDir;
                        currentState = DogState.Pounce;
                        stateTimer = pounceDuration;
                    }
                }
                break;

            case DogState.Pounce:
                float pounceDistanceFromPlayer = Vector2.Distance(rb.position, player.position);
                if (pounceDistanceFromPlayer <= catchDistance)
                {
                    CatchPlayer();
                    return;
                }

                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    currentState = DogState.Recovery;
                    stateTimer = recoveryTime;
                }
                break;

            case DogState.Recovery:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    currentState = playerDetected ? DogState.Chase : DogState.Patrol;
                }
                break;
        }

        ApplyStateMovement();
        ApplyAnimatorState();
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        if (PauseController.IsGamePaused || MenuController.IsMenuOpen || hasCaughtPlayer)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        switch (currentState)
        {
            case DogState.Patrol:
            case DogState.Chase:
                rb.linearVelocity = moveDir * GetCurrentMoveSpeed();
                break;

            case DogState.Windup:
            case DogState.Recovery:
                rb.linearVelocity = Vector2.zero;
                break;

            case DogState.Pounce:
                rb.linearVelocity = pounceDirection * pounceSpeed;
                break;
        }
    }

    private float GetCurrentMoveSpeed()
    {
        return currentState == DogState.Chase ? chaseSpeed : patrolSpeed;
    }

    private void ApplyStateMovement()
    {
        switch (currentState)
        {
            case DogState.Patrol:
                moveDir = GetPatrolDirection();
                break;

            case DogState.Chase:
                moveDir = player != null
                    ? ((Vector2)player.position - rb.position).normalized
                    : Vector2.zero;
                break;

            case DogState.Windup:
                moveDir = Vector2.zero;
                if (player != null)
                {
                    Vector2 toPlayer = (Vector2)player.position - rb.position;
                    if (toPlayer.sqrMagnitude > 0.0001f)
                    {
                        lastMoveDir = toPlayer.normalized;
                    }
                }
                break;

            case DogState.Pounce:
                moveDir = pounceDirection;
                if (pounceDirection.sqrMagnitude > 0.0001f)
                {
                    lastMoveDir = pounceDirection.normalized;
                }
                break;

            case DogState.Recovery:
                moveDir = Vector2.zero;
                break;
        }
    }

    private Vector2 GetPatrolDirection()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return Vector2.zero;

        if (currentWaypoint >= patrolPoints.Length)
            currentWaypoint = 0;

        Transform target = patrolPoints[currentWaypoint];
        if (target == null)
            return Vector2.zero;

        Vector2 direction = (Vector2)target.position - rb.position;
        if (direction.magnitude <= waypointDistance)
        {
            currentWaypoint = (currentWaypoint + 1) % patrolPoints.Length;
            target = patrolPoints[currentWaypoint];
            if (target == null)
                return Vector2.zero;

            direction = (Vector2)target.position - rb.position;
        }

        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.zero;
    }

    private void StopMovement()
    {
        moveDir = Vector2.zero;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        ApplyAnimatorState();
    }

    private void ApplyAnimatorState()
    {
        if (animator == null)
            return;

        bool isPouncing = currentState == DogState.Pounce;
        bool isMoving = moveDir.sqrMagnitude > 0.0001f;

        if (isMoving)
        {
            lastMoveDir = moveDir;
            animator.SetBool("isWalking", true);
            animator.SetFloat("InputX", moveDir.x);
            animator.SetFloat("InputY", moveDir.y);
            animator.SetFloat("LastInputX", lastMoveDir.x);
            animator.SetFloat("LastInputY", lastMoveDir.y);
        }
        else
        {
            if (wasMoving)
            {
                animator.SetFloat("LastInputX", lastMoveDir.x);
                animator.SetFloat("LastInputY", lastMoveDir.y);
            }

            animator.SetBool("isWalking", false);
            animator.SetFloat("InputX", 0f);
            animator.SetFloat("InputY", 0f);
            animator.SetFloat("LastInputX", lastMoveDir.x);
            animator.SetFloat("LastInputY", lastMoveDir.y);
        }

        animator.SetBool("isPouncing", isPouncing);
        wasMoving = isMoving;
    }

    void UpdateDetectionVisual()
    {
        if (detectionVisual == null || playerWalking == null)
            return;

        SpriteRenderer visualRenderer = detectionVisual.GetComponent<SpriteRenderer>();
        if (visualRenderer == null || visualRenderer.sprite == null)
            return;

        bool useSneakRadius = playerWalking.IsSneaking && !isEngagedWithPlayer;
        float radius = useSneakRadius ? sneakingDetectionRadius : detectionRadius;
        Vector2 spriteSize = visualRenderer.sprite.bounds.size;
        float diameter = radius * 2f;

        detectionVisual.localScale = new Vector3(
            diameter / spriteSize.x,
            diameter / spriteSize.y,
            1f
        );
    }

    void CatchPlayer()
    {
        if (hasCaughtPlayer)
            return;

        hasCaughtPlayer = true;
        StopMovement();

        Debug.Log("DOG HAS CAUGHT THE PLAYER!");

        if (CatchManager.Instance != null)
        {
            CatchManager.Instance.PlayerCaught();
        }

        StartCoroutine(ResetCatch());
    }

    IEnumerator ResetCatch()
    {
        yield return new WaitForSeconds(2f);
        hasCaughtPlayer = false;
    }
}