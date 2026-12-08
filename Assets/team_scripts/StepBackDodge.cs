using System.Collections;
using UnityEngine;

public class StepBackDodge : MonoBehaviour
{
    [Header("Dodge Settings")]
    public float stepDistance = 4f;      // Increased distance for a further step-back
    public float dodgeDuration = 0.18f; // Slightly longer duration to keep the longer slide smooth
    public float cooldown = 0.5f;        // Delay before they can press Z again

    private Vector2 lastMoveDir = Vector2.down; // Default facing direction
    private bool isDodging = false;
    private float nextDodgeTime = 0f;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        // Reset state when entering a new scene or re-enabling the player
        isDodging = false;
        nextDodgeTime = 0f;
    }

    void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        if (moveX != 0 || moveY != 0)
        {
            lastMoveDir = new Vector2(moveX, moveY).normalized;
        }

        if (Input.GetKeyDown(KeyCode.Z) && !isDodging && Time.time >= nextDodgeTime)
        {
            StartCoroutine(PerformStepBack());
        }
    }

    IEnumerator PerformStepBack()
    {
        isDodging = true;
        nextDodgeTime = Time.time + cooldown;

        Vector2 backDir = -lastMoveDir;
        float elapsed = 0f;
        float speed = stepDistance / dodgeDuration;

        while (elapsed < dodgeDuration)
        {
            Vector2 step = backDir * speed * Time.deltaTime;

            if (rb != null)
                rb.MovePosition(rb.position + step);
            else
                transform.Translate(step);

            elapsed += Time.deltaTime;
            yield return null;
        }

        isDodging = false;
    }
}