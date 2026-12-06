using System.Collections;
using UnityEngine;

public class ConfusionHazard : MonoBehaviour
{
    [Header("Confusion Settings")]
    public float confusionDuration = 3.0f;
    public float fogCooldown = 4.0f;
    public float triggerRadius = 1.0f;

    [Header("Visual Feedback")]
    public Color confusionTint = new Color(0.45f, 1f, 0.35f, 1f);

    private static float confusionEndTime = -1f;
    private static Rigidbody2D sharedRb;
    private static SpriteRenderer sharedSprite;
    private static Color baseColor = Color.white;
    private static bool hasBaseColor = false;
    private static Coroutine activeVisualRoutine;
    private static MonoBehaviour runner;

    private float nextTriggerTime = 0f;
    private Transform cachedPlayer;

    private static bool IsConfused => Time.time < confusionEndTime;

    void Awake()
    {
        if (runner == null) runner = this;
    }

    void Start()
    {
        Walking walking = FindFirstObjectByType<Walking>();
        if (walking != null)
        {
            cachedPlayer = walking.transform;
            return;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) cachedPlayer = playerObj.transform;
    }

    void Update()
    {
        if (Time.time < nextTriggerTime || cachedPlayer == null) return;

        if (Vector2.Distance(transform.position, cachedPlayer.position) <= triggerRadius)
        {
            TryActivate(cachedPlayer.gameObject);
        }
    }

    void LateUpdate()
    {
        if (!IsConfused)
        {
            if (hasBaseColor)
            {
                RestoreState();
            }
            return;
        }

        if (sharedRb != null)
        {
            sharedRb.linearVelocity = -sharedRb.linearVelocity;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time < nextTriggerTime) return;

        Walking walking = other.GetComponentInParent<Walking>();
        if (walking != null || other.CompareTag("Player"))
        {
            GameObject target = walking != null ? walking.gameObject : other.gameObject;
            TryActivate(target);
        }
    }

    void TryActivate(GameObject hitObj)
    {
        nextTriggerTime = Time.time + fogCooldown;

        Walking walking = hitObj.GetComponentInParent<Walking>();
        Transform playerRoot = walking != null ? walking.transform : hitObj.transform.root;

        sharedRb = playerRoot.GetComponent<Rigidbody2D>();
        SpriteRenderer sprite = playerRoot.GetComponentInChildren<SpriteRenderer>();

        if (!hasBaseColor && sprite != null)
        {
            sharedSprite = sprite;
            baseColor = sprite.color;
            hasBaseColor = true;
        }

        confusionEndTime = Time.time + confusionDuration;

        MonoBehaviour host = runner != null ? runner : this;
        if (activeVisualRoutine != null)
        {
            host.StopCoroutine(activeVisualRoutine);
        }
        activeVisualRoutine = host.StartCoroutine(TintRoutine(confusionTint));
    }

    private static IEnumerator TintRoutine(Color tint)
    {
        while (Time.time < confusionEndTime)
        {
            if (sharedSprite != null && hasBaseColor)
            {
                float pulse = Mathf.PingPong(Time.time * 5f, 1f);
                sharedSprite.color = Color.Lerp(baseColor, tint, 0.55f + (pulse * 0.45f));
            }
            yield return null;
        }

        RestoreState();
    }

    private static void RestoreState()
    {
        if (sharedSprite != null && hasBaseColor)
        {
            sharedSprite.color = baseColor;
        }

        sharedRb = null;
        sharedSprite = null;
        hasBaseColor = false;
        activeVisualRoutine = null;
        confusionEndTime = -1f;
    }

    void OnDestroy()
    {
        if (runner == this)
        {
            RestoreState();
            runner = null;
        }
    }
}