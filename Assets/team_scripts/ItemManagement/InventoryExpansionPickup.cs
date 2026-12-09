using System.Text;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class InventoryExpansionPickup : MonoBehaviour
{
    [SerializeField] private int slotsToAdd = 4;
    [SerializeField] private bool pickupOnTouch = true;
    [SerializeField] private string pickupId;

    private bool playerInRange;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        EnsurePickupId();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying && string.IsNullOrWhiteSpace(pickupId))
        {
            EnsurePickupId();
        }
    }

    [ContextMenu("Regenerate Pickup ID")]
    private void EnsurePickupId()
    {
        string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
            ? gameObject.scene.name
            : "NoScene";

        StringBuilder sb = new StringBuilder(transform.name);
        Transform current = transform;
        while (current.parent != null)
        {
            current = current.parent;
            sb.Insert(0, current.name + "/");
        }

        pickupId = $"{sceneName}:{sb}";
    }

    private void Start()
    {
        if (string.IsNullOrWhiteSpace(pickupId))
        {
            EnsurePickupId();
        }

        if (InventoryController.Instance != null && InventoryController.Instance.IsPickupCollected(pickupId))
        {
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;

        if (pickupOnTouch)
        {
            TryCollect();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
    }

    private void Update()
    {
        if (!pickupOnTouch && playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            TryCollect();
        }
    }

    private void TryCollect()
    {
        if (InventoryController.Instance == null) return;

        if (InventoryController.Instance.ExpandSlots(slotsToAdd))
        {
            if (PickupPopupUI.Instance != null)
            {
                if (TryGetComponent(out ItemData itemData))
                {
                    PickupPopupUI.Instance.ShowPickup(itemData, 1);
                }
                else
                {
                    PickupPopupUI.Instance.ShowMessage($"Expanded inventory (+{slotsToAdd} slots)");
                }
            }

            if (!string.IsNullOrWhiteSpace(pickupId))
            {
                InventoryController.Instance.MarkPickupCollected(pickupId);
            }

            gameObject.SetActive(false);
        }
    }
}