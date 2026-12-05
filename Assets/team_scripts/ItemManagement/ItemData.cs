using UnityEngine;

public class ItemData : MonoBehaviour
{
    [Header("Item Info")]
    public string itemName;
    public string keyId;
    [TextArea(3, 10)]
    public string itemDescription;

    [Header("Preview Visual")]
    public Sprite previewSprite;

    [Header("Stacking & World Drop")]
    public bool isStackable = false;
    public int maxStackSize = 1;
    public GameObject worldPrefab;
}