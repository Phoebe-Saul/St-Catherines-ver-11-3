using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class InventoryController : MonoBehaviour
{
    public static InventoryController Instance;

    [Header("Grid & Slot Setup")]
    public GameObject inventoryPanel;
    public string inventoryPanelName = "ItemSlots"; // Fallback lookup in new scenes
    public GameObject slotPrefab;
    public int slotCount = 12;
    public GameObject[] itemPrefabs; // Optional starting items

    [Header("World Drop Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float dropDistance = 1.2f;

    private readonly List<Slot> spawnedSlots = new List<Slot>();
    private readonly List<GameObject> slotItemPrefabs = new List<GameObject>();
    private readonly List<int> slotQuantities = new List<int>();

    private int selectedSlotIndex = -1;
    private bool hasInitializedData = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            // DontDestroyOnLoad only works on root GameObjects
            if (transform.parent != null)
            {
                Debug.LogWarning($"[InventoryController] '{gameObject.name}' was child of '{transform.parent.name}'. Detaching to root before DontDestroyOnLoad.");
                transform.SetParent(null, true);
            }

            DontDestroyOnLoad(gameObject);
            EnsureDataListsSized();
            Debug.Log($"[InventoryController] Initialized persistent instance #{GetInstanceID()} in scene '{gameObject.scene.name}'.");
        }
        else if (Instance != this)
        {
            Debug.Log($"[InventoryController] Destroying duplicate instance #{GetInstanceID()} in scene '{gameObject.scene.name}'. Keeping #{Instance.GetInstanceID()}.");
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (!hasInitializedData)
        {
            InitializeStartingData();
        }

        RebuildSlotsForCurrentScene();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        int nonNullCount = GetNonNullItemCount();
        Debug.Log($"[InventoryController] OnSceneLoaded '{scene.name}' (mode={mode}) on instance #{GetInstanceID()}. Stored items before rebuild: {nonNullCount}");
        StartCoroutine(RestoreSceneUIFrameDelayed(scene));
    }

    private IEnumerator RestoreSceneUIFrameDelayed(Scene scene)
    {
        // Wait one frame so newly loaded scene objects finish Awake/Start
        yield return null;

        ResolveSceneReferences();
        RebuildSlotsForCurrentScene();
        Debug.Log($"[InventoryController] After rebuild in '{scene.name}': stored items={GetNonNullItemCount()}, spawnedSlots={spawnedSlots.Count}, panel={(inventoryPanel != null ? inventoryPanel.name : "NULL")}");
    }

    private int GetNonNullItemCount()
    {
        int count = 0;
        for (int i = 0; i < slotItemPrefabs.Count; i++)
        {
            if (slotItemPrefabs[i] != null && slotQuantities[i] > 0)
            {
                count++;
            }
        }
        return count;
    }

    private void ResolveSceneReferences()
    {
        if (inventoryPanel == null && !string.IsNullOrEmpty(inventoryPanelName))
        {
            inventoryPanel = FindSceneObjectByNameIncludingInactive(inventoryPanelName);
        }

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }
    }

    private GameObject FindSceneObjectByNameIncludingInactive(string targetName)
    {
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject obj = allObjects[i];
            if (obj == null) continue;
            if (!obj.scene.IsValid() || !obj.scene.isLoaded) continue;
            if (obj.name == targetName) return obj;
        }
        return null;
    }

    private void EnsureDataListsSized()
    {
        while (slotItemPrefabs.Count < slotCount)
        {
            slotItemPrefabs.Add(null);
        }
        while (slotQuantities.Count < slotCount)
        {
            slotQuantities.Add(0);
        }
    }

    private void InitializeStartingData()
    {
        EnsureDataListsSized();

        if (itemPrefabs != null)
        {
            int count = Mathf.Min(slotCount, itemPrefabs.Length);
            for (int i = 0; i < count; i++)
            {
                if (itemPrefabs[i] != null)
                {
                    slotItemPrefabs[i] = itemPrefabs[i];
                    slotQuantities[i] = 1;
                }
            }
        }

        hasInitializedData = true;
    }

    public void RebuildSlotsForCurrentScene()
    {
        EnsureDataListsSized();

        if (inventoryPanel == null && !string.IsNullOrEmpty(inventoryPanelName))
        {
            inventoryPanel = FindSceneObjectByNameIncludingInactive(inventoryPanelName);
        }

        if (inventoryPanel == null || slotPrefab == null)
        {
            Debug.LogWarning($"[InventoryController] Missing inventoryPanel ({inventoryPanel}) or slotPrefab ({slotPrefab}) in current scene.");
            return;
        }

        for (int c = inventoryPanel.transform.childCount - 1; c >= 0; c--)
        {
            Destroy(inventoryPanel.transform.GetChild(c).gameObject);
        }

        spawnedSlots.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            Slot slot = Instantiate(slotPrefab, inventoryPanel.transform).GetComponent<Slot>();
            slot.slotIndex = i;
            spawnedSlots.Add(slot);

            GameObject prefabToRestore = slotItemPrefabs[i];
            int qty = slotQuantities[i];

            if (prefabToRestore != null && qty > 0)
            {
                SpawnVisualItemInSlot(i, prefabToRestore, qty);
            }
        }

        selectedSlotIndex = -1;
    }

    // Called by WorldPickup when pressing E
    public bool AddItem(GameObject itemPrefabToAdd, int amount = 1)
    {
        EnsureDataListsSized();

        if (itemPrefabToAdd.scene.IsValid())
{
    Debug.LogWarning($"[InventoryController] Rejected scene object '{itemPrefabToAdd.name}'. Pass a Project prefab asset instead.");
    return false;
}

        if (itemPrefabToAdd == null)
        {
            Debug.LogWarning("[InventoryController] AddItem was called with a NULL prefab! Check WorldPickup's item reference.");
            return false;
        }

        if (amount <= 0) return false;

        ItemData incomingData = itemPrefabToAdd.GetComponent<ItemData>();
        int remaining = amount;

        // 1. Stack into matching slots if stackable
        if (incomingData != null && incomingData.isStackable)
        {
            for (int i = 0; i < slotCount; i++)
            {
                if (slotItemPrefabs[i] == null || slotQuantities[i] <= 0) continue;

                ItemData existingData = slotItemPrefabs[i].GetComponent<ItemData>();
                if (existingData != null && existingData.itemName == incomingData.itemName && slotQuantities[i] < incomingData.maxStackSize)
                {
                    int space = incomingData.maxStackSize - slotQuantities[i];
                    int toMove = Mathf.Min(space, remaining);
                    slotQuantities[i] += toMove;
                    remaining -= toMove;

                    if (i < spawnedSlots.Count)
                    {
                        UpdateSlotQuantityText(i);
                    }

                    Debug.Log($"[InventoryController] Stacked '{itemPrefabToAdd.name}' into slot {i}. New qty={slotQuantities[i]} on instance #{GetInstanceID()}.");

                    if (remaining <= 0) return true;
                }
            }
        }

        // 2. Place remaining items into open slots
        for (int i = 0; i < slotCount; i++)
        {
            if (slotItemPrefabs[i] == null || slotQuantities[i] <= 0)
            {
                int cap = (incomingData != null && incomingData.isStackable) ? incomingData.maxStackSize : 1;
                int toPlace = Mathf.Min(cap, remaining);

                slotItemPrefabs[i] = itemPrefabToAdd;
                slotQuantities[i] = toPlace;

                if (i < spawnedSlots.Count)
                {
                    SpawnVisualItemInSlot(i, itemPrefabToAdd, toPlace);
                }

                Debug.Log($"[InventoryController] Added '{itemPrefabToAdd.name}' (qty={toPlace}, isSceneObj={itemPrefabToAdd.scene.IsValid()}) to slot {i} on instance #{GetInstanceID()}.");

                remaining -= toPlace;

                if (remaining <= 0) return true;
            }
        }

        if (remaining == amount)
        {
            Debug.Log("Inventory is full!");
            return false;
        }

        return true;
    }

    private void SpawnVisualItemInSlot(int index, GameObject itemPrefab, int quantity)
    {
        if (index < 0 || index >= spawnedSlots.Count || spawnedSlots[index] == null || itemPrefab == null) return;

        bool isSceneObj = itemPrefab.scene.IsValid();
        if (isSceneObj)
        {
            Debug.LogWarning($"[InventoryController] '{itemPrefab.name}' is a SCENE object, not a Project prefab! Swap it to a prefab asset.");
        }

        GameObject item = Instantiate(itemPrefab, spawnedSlots[index].transform);
        RectTransform rect = item.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        spawnedSlots[index].currentItem = item;
        UpdateSlotQuantityText(index);
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= spawnedSlots.Count || spawnedSlots[index].currentItem == null)
        {
            selectedSlotIndex = -1;
            return;
        }

        selectedSlotIndex = index;
    }

    // Hook to your "Use" UI button
    public void UseSelectedItem()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount) return;
        if (slotItemPrefabs[selectedSlotIndex] == null) return;

        ItemData data = slotItemPrefabs[selectedSlotIndex].GetComponent<ItemData>();
        if (data != null)
        {
            Debug.Log($"Used {data.itemName}");
        }

        ConsumeOneFromSelectedSlot();
    }

    // Hook to your "Drop" UI button
    public void DropSelectedItem()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount) return;
        if (slotItemPrefabs[selectedSlotIndex] == null) return;

        ItemData data = slotItemPrefabs[selectedSlotIndex].GetComponent<ItemData>();
        if (data != null && data.worldPrefab != null && playerTransform != null)
        {
            Vector3 dropPos = playerTransform.position + (Vector3)(playerTransform.up * dropDistance);
            GameObject dropped = Instantiate(data.worldPrefab, dropPos, Quaternion.identity);
            if (dropped.TryGetComponent(out WorldPickup pickup))
            {
                pickup.SetItem(slotItemPrefabs[selectedSlotIndex], 1);
            }
        }

        ConsumeOneFromSelectedSlot();
    }

    private void ConsumeOneFromSelectedSlot()
    {
        slotQuantities[selectedSlotIndex]--;
        if (slotQuantities[selectedSlotIndex] <= 0)
        {
            if (selectedSlotIndex < spawnedSlots.Count && spawnedSlots[selectedSlotIndex].currentItem != null)
            {
                Destroy(spawnedSlots[selectedSlotIndex].currentItem);
                spawnedSlots[selectedSlotIndex].currentItem = null;
            }

            slotItemPrefabs[selectedSlotIndex] = null;
            slotQuantities[selectedSlotIndex] = 0;

            selectedSlotIndex = -1;
            InventoryUIManager.Instance?.ClearHoverInfo();
            InventoryUIManager.Instance?.ClearPreview();
        }
        else if (selectedSlotIndex < spawnedSlots.Count)
        {
            UpdateSlotQuantityText(selectedSlotIndex);
        }
    }

    private void UpdateSlotQuantityText(int index)
    {
        if (index < 0 || index >= spawnedSlots.Count) return;
        GameObject itemObj = spawnedSlots[index].currentItem;
        if (itemObj == null) return;

        TMP_Text qtyText = itemObj.GetComponentInChildren<TMP_Text>();
        if (qtyText != null)
        {
            bool showCount = slotQuantities[index] > 1;
            qtyText.text = showCount ? slotQuantities[index].ToString() : "";
            qtyText.gameObject.SetActive(showCount);
        }
    }

    public int SlotCount => slotCount;

    public GameObject GetSlotItemPrefab(int index)
    {
        if (index < 0 || index >= slotItemPrefabs.Count) return null;
        return slotItemPrefabs[index];
    }

    public int GetSlotQuantity(int index)
    {
        if (index < 0 || index >= slotQuantities.Count) return 0;
        return slotQuantities[index];
    }

    public void RemoveFromSlot(int index, int amount)
    {
        if (index < 0 || index >= slotCount || amount <= 0) return;
        if (slotItemPrefabs[index] == null) return;

        slotQuantities[index] -= amount;
        if (slotQuantities[index] <= 0)
        {
            if (index < spawnedSlots.Count && spawnedSlots[index].currentItem != null)
            {
                Destroy(spawnedSlots[index].currentItem);
                spawnedSlots[index].currentItem = null;
            }

            slotItemPrefabs[index] = null;
            slotQuantities[index] = 0;

            if (selectedSlotIndex == index)
            {
                selectedSlotIndex = -1;
                InventoryUIManager.Instance?.ClearHoverInfo();
                InventoryUIManager.Instance?.ClearPreview();
            }
        }
        else if (index < spawnedSlots.Count)
        {
            UpdateSlotQuantityText(index);
        }
    }

    private readonly HashSet<string> collectedPickupIds = new HashSet<string>();

public bool IsPickupCollected(string pickupId)
{
    if (string.IsNullOrWhiteSpace(pickupId)) return false;
    return collectedPickupIds.Contains(pickupId);
}

public void MarkPickupCollected(string pickupId)
{
    if (string.IsNullOrWhiteSpace(pickupId)) return;
    collectedPickupIds.Add(pickupId);
}

public void ClearCollectedPickups()
{
    collectedPickupIds.Clear();
}
}