using UnityEngine;

public class ItemData : MonoBehaviour
{
    [Header("Item Info")]
    public string itemName;
    public string keyId;
    [TextArea(3, 10)]
    public string itemDescription;
    [Tooltip("Optional override. Leave blank to default to 'Picked up [Item Name]'.")]
    public string pickupMessage;

    [Header("Preview Visual")]
    public Sprite previewSprite;

    [Header("Stacking & World Drop")]
    public bool isStackable = false;
    public int maxStackSize = 1;
    public GameObject worldPrefab;

    public string GetPickupMessage(int quantity = 1)
    {
        if (!string.IsNullOrWhiteSpace(pickupMessage))
        {
            return pickupMessage;
        }

        string displayName = string.IsNullOrWhiteSpace(itemName) ? gameObject.name : itemName;
        return quantity > 1
            ? $"Picked up {displayName} (x{quantity})"
            : $"Picked up {displayName}";
    }
}