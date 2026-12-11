using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Boss2 : MonoBehaviour
{
    [Header("Target & Movement")]
    [Tooltip("Drag Mary here, or leave empty to auto-find object tagged 'Player' or named 'Mary'.")]
    public Transform target;
    public float chaseSpeed = 4.5f;
    public float hoverAmplitude = 0.4f;
    public float hoverFrequency = 2.5f;
    public float preferredDistance = 1.5f;

    [Header("Boss Health & Defeat")]
    public int maxHealth = 50;
    public int currentHealth;
    [Tooltip("Optional effect spawned when Throne is defeated.")]
    public GameObject deathEffect;

    [Header("Health Damage")]
    [Tooltip("Health damage dealt by the light flash attack.")]
    public int flashDamage = 10;
    [Tooltip("Health damage dealt when the angel touches Mary.")]
    public int contactDamage = 10;
    public float contactDamageCooldown = 1.0f;

    [Header("Light Flash Attack")]
    public float flashInterval = 4.0f;
    public float telegraphDuration = 0.7f;
    public float maxFlashRadius = 8.0f;
    public float blindDuration = 2.0f;
    public float disorientDuration = 2.5f;

    [Header("Visuals & UI (Optional)")]
    public Image blindScreenOverlay;
    public GameObject telegraphEffect;

    private Rigidbody2D rb;
    private float flashTimer;
    private float nextContactDamageTime;
    private bool isFlashing;
    private bool isDefeated;
    private float hoverSeed;
    private bool loggedMissingTarget;
    private Coroutine disorientRoutine;
    private Coroutine blindRoutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogWarning("[Boss2] No Rigidbody2D found on Throne. Adding one automatically.");
            rb = gameObject.AddComponent<Rigidbody2D>();
        }

        rb.gravityScale = 0f;
        currentHealth = maxHealth;
        hoverSeed = Random.Range(0f, 100f);
        flashTimer = flashInterval;

        EnsureBlindOverlayExists();

        if (telegraphEffect != null)
            telegraphEffect.SetActive(false);

        SetOverlayAlpha(0f);
    }

    void Start()
    {
        FindTargetIfNeeded();
    }

    private void EnsureBlindOverlayExists()
    {
        if (blindScreenOverlay != null)
        {
            blindScreenOverlay.raycastTarget = false;
            return;
        }

        GameObject overlayObj = new GameObject("Boss2_AutoBlindOverlay");
        Canvas canvas = overlayObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = overlayObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject imageObj = new GameObject("FlashImage");
        imageObj.transform.SetParent(overlayObj.transform, false);

        Image img = imageObj.AddComponent<Image>();
        img.color = new Color(1f, 0.98f, 0.85f, 0f);
        img.raycastTarget = false;

        RectTransform rect = img.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        blindScreenOverlay = img;
    }

    private void FindTargetIfNeeded()
    {
        if (target != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            playerObj = GameObject.Find("Mary");
        }

        if (playerObj != null)
        {
            target = playerObj.transform;
        }
        else if (!loggedMissingTarget)
        {
            loggedMissingTarget = true;
            Debug.LogWarning("[Boss2] Could not find target. Assign Mary in the Inspector or set her Tag to 'Player'.");
        }
    }

    void Update()
    {
        if (isDefeated) return;

        if (target == null)
        {
            FindTargetIfNeeded();
            return;
        }

        if (!isFlashing)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                flashTimer = flashInterval;
                StartCoroutine(LightFlashSequence());
            }
        }
    }

    void FixedUpdate()
    {
        if (isDefeated || target == null || rb == null) return;

        Vector2 currentPos = rb.position;
        Vector2 targetPos = target.position;
        Vector2 toTarget = targetPos - currentPos;
        float distance = toTarget.magnitude;

        Vector2 moveDir = distance > preferredDistance ? toTarget.normalized : Vector2.zero;
        float bobOffset = Mathf.Cos((Time.time + hoverSeed) * hoverFrequency) * hoverAmplitude;
        Vector2 desiredVelocity = moveDir * chaseSpeed + new Vector2(0f, bobOffset);

        if (rb.bodyType == RigidbodyType2D.Dynamic)
        {
            rb.linearVelocity = desiredVelocity;
        }
        else
        {
            rb.MovePosition(currentPos + desiredVelocity * Time.fixedDeltaTime);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryContactDamage(other.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryContactDamage(collision.gameObject);
    }

    private void TryContactDamage(GameObject hitObject)
    {
        if (isDefeated || contactDamage <= 0) return;
        if (Time.time < nextContactDamageTime) return;

        bool isPlayer = hitObject.CompareTag("Player") ||
                        (target != null && (hitObject.transform == target || hitObject.transform.IsChildOf(target)));

        if (!isPlayer) return;

        nextContactDamageTime = Time.time + contactDamageCooldown;
        DealHealthDamage(hitObject, contactDamage);
    }

    private IEnumerator LightFlashSequence()
    {
        isFlashing = true;

        if (telegraphEffect != null)
            telegraphEffect.SetActive(true);

        yield return new WaitForSeconds(telegraphDuration);

        if (telegraphEffect != null)
            telegraphEffect.SetActive(false);

        if (target != null && !isDefeated)
        {
            float distToPlayer = Vector2.Distance(transform.position, target.position);
            if (distToPlayer <= maxFlashRadius)
            {
                ApplyBlindAndDisorient(target.gameObject);
            }
        }

        isFlashing = false;
    }

    private void ApplyBlindAndDisorient(GameObject player)
    {
        if (flashDamage > 0)
        {
            DealHealthDamage(player, flashDamage);
        }

        if (blindScreenOverlay != null)
        {
            if (blindRoutine != null)
                StopCoroutine(blindRoutine);

            blindRoutine = StartCoroutine(BlindScreenRoutine());
        }

        if (disorientRoutine != null)
            StopCoroutine(disorientRoutine);

        disorientRoutine = StartCoroutine(DisorientPlayerRoutine(player));
    }

    private void DealHealthDamage(GameObject playerObj, int amount)
    {
        PlayerHealth health = playerObj.GetComponent<PlayerHealth>();
        if (health == null)
            health = playerObj.GetComponentInParent<PlayerHealth>();
        if (health == null)
            health = playerObj.GetComponentInChildren<PlayerHealth>();
        if (health == null)
            health = FindFirstObjectByType<PlayerHealth>();

        if (health != null)
        {
            health.TakeDamage(amount);
        }
        else
        {
            Debug.LogWarning("[Boss2] Could not find PlayerHealth component.");
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDefeated || amount <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log($"[Boss2] Throne HP: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            Defeat();
        }
    }

    public void Defeat()
    {
        if (isDefeated) return;
        isDefeated = true;

        StopAllCoroutines();

        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            rb.linearVelocity = Vector2.zero;
        }

        SetOverlayAlpha(0f);

        if (target != null)
            target.SendMessage("SetDisoriented", false, SendMessageOptions.DontRequireReceiver);

        if (deathEffect != null)
            Instantiate(deathEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }

    private IEnumerator BlindScreenRoutine()
    {
        SetOverlayAlpha(1f);
        float elapsed = 0f;

        while (elapsed < blindDuration)
        {
            elapsed += Time.deltaTime;
            SetOverlayAlpha(Mathf.Lerp(1f, 0f, elapsed / blindDuration));
            yield return null;
        }

        SetOverlayAlpha(0f);
        blindRoutine = null;
    }

    private IEnumerator DisorientPlayerRoutine(GameObject player)
    {
        player.SendMessage("SetDisoriented", true, SendMessageOptions.DontRequireReceiver);
        yield return new WaitForSeconds(disorientDuration);
        player.SendMessage("SetDisoriented", false, SendMessageOptions.DontRequireReceiver);
        disorientRoutine = null;
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (blindScreenOverlay == null) return;
        Color c = blindScreenOverlay.color;
        c.a = alpha;
        blindScreenOverlay.color = c;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.95f, 0.5f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, maxFlashRadius);
    }
}