using System.Text;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WorldPickup : MonoBehaviour
{
    [Header("Item Settings")]
    [Tooltip("Drag the UI item prefab (with ItemData attached) that goes into the inventory slot")]
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private int quantity = 1;
    [SerializeField] private bool pickupOnTouch = false;

    [Header("Persistence")]
    [SerializeField] private string pickupId;

    private bool playerInRange;
    private bool isDroppedPickup;
    private float spawnTime;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        EnsurePickupId();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying && !isDroppedPickup && string.IsNullOrWhiteSpace(pickupId))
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

        string hierarchyPath = GetHierarchyPath(transform);
        pickupId = $"{sceneName}:{hierarchyPath}";
    }

    private static string GetHierarchyPath(Transform current)
    {
        StringBuilder sb = new StringBuilder(current.name);
        while (current.parent != null)
        {
            current = current.parent;
            sb.Insert(0, current.name + "/");
        }
        return sb.ToString();
    }

    private void Awake()
    {
        spawnTime = Time.time;
    }

    private void Start()
    {
        if (!isDroppedPickup)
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
    }

    private void Update()
    {
        if (!pickupOnTouch && playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            TryCollect();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (pickupOnTouch && Time.time - spawnTime > 0.25f)
        {
            TryCollect();
        }
        else
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }

    private void TryCollect()
    {
        if (itemPrefab == null)
        {
            Debug.LogWarning($"WorldPickup on {gameObject.name} is missing an itemPrefab reference!");
            return;
        }

        bool isMapUnlockPickup = itemPrefab.TryGetComponent(out ItemData data)
            && data.unlocksMap
            && !string.IsNullOrWhiteSpace(data.mapId);

        if (isMapUnlockPickup)
        {
            MapUIManager.Instance?.UnlockMap(data.mapId);

            if (PickupPopupUI.Instance != null)
            {
                PickupPopupUI.Instance.ShowPickup(data, quantity);
            }
        }
        else
        {
            if (InventoryController.Instance != null && !InventoryController.Instance.AddItem(itemPrefab, quantity))
            {
                return;
            }

            if (data != null)
            {
                if (!data.isInventoryExpansion && PickupPopupUI.Instance != null)
                {
                    PickupPopupUI.Instance.ShowPickup(data, quantity);
                }

                if (InventoryUIManager.Instance != null)
                {
                    InventoryUIManager.Instance.DisplayHoverInfo(data);
                    InventoryUIManager.Instance.SelectAndAnimateItem(data);
                }
            }
        }

        if (!isDroppedPickup && InventoryController.Instance != null && !string.IsNullOrWhiteSpace(pickupId))
        {
            InventoryController.Instance.MarkPickupCollected(pickupId);
        }

        Destroy(gameObject);
    }

    public void SetItem(GameObject newItemPrefab, int newQuantity = 1, string newPickupId = "")
    {
        itemPrefab = newItemPrefab;
        quantity = Mathf.Max(1, newQuantity);
        pickupId = newPickupId;
        isDroppedPickup = string.IsNullOrWhiteSpace(newPickupId);
        spawnTime = Time.time;
    }
}