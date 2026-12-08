using UnityEngine;

public class WestGateLock : MonoBehaviour
{
    public static WestGateLock ActiveGateInRange;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer gateRenderer;
    [SerializeField] private Sprite closedGateSprite;
    [SerializeField] private Sprite openGateSprite;
    [SerializeField] private GameObject gateClosedVisual;
    [SerializeField] private GameObject gateOpenVisual;

    [Header("Collision")]
    [SerializeField] private Collider2D gateCollider;
    [SerializeField] private bool disableAllChildColliders = true;

    private bool isUnlocked;

    private void Awake()
    {
        if (gateRenderer == null)
        {
            gateRenderer = GetComponent<SpriteRenderer>();
        }

        if (gateRenderer != null && closedGateSprite != null && !isUnlocked)
        {
            gateRenderer.sprite = closedGateSprite;
        }

        if (gateClosedVisual != null)
        {
            gateClosedVisual.SetActive(!isUnlocked);
        }

        if (gateOpenVisual != null)
        {
            gateOpenVisual.SetActive(isUnlocked);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isUnlocked && other.CompareTag("Player"))
        {
            ActiveGateInRange = this;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && ActiveGateInRange == this)
        {
            ActiveGateInRange = null;
        }
    }

    public void UnlockWithKey()
    {
        if (isUnlocked) return;

        isUnlocked = true;

        if (ActiveGateInRange == this)
        {
            ActiveGateInRange = null;
        }

        if (gateRenderer != null && openGateSprite != null)
        {
            gateRenderer.sprite = openGateSprite;
        }

        if (gateClosedVisual != null)
        {
            gateClosedVisual.SetActive(false);
        }

        if (gateOpenVisual != null)
        {
            gateOpenVisual.SetActive(true);
        }

        if (gateCollider != null)
        {
            gateCollider.enabled = false;
        }

        if (disableAllChildColliders)
        {
            Collider2D[] childColliders = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < childColliders.Length; i++)
            {
                if (!childColliders[i].isTrigger)
                {
                    childColliders[i].enabled = false;
                }
            }
        }
    }
}