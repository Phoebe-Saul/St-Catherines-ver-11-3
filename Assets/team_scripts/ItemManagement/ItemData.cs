using UnityEngine;

public class ItemData : MonoBehaviour
{
    [Header("Item Info")]
    public string itemName;
    public string keyId;
    [TextArea(3, 10)]
    public string itemDescription;
    [Tooltip("optional override. leave blank to default to 'Picked up [Item Name]'.")]
    public string pickupMessage;

    [Header("Map Unlock")]
    public bool unlocksMap = false;
    public string mapId;

    [Header("Inventory Expansion")]
    public bool isInventoryExpansion = false;
    public int slotsToAddOnUse = 2;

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