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
    public string inventoryPanelName = "ItemSlots"; // fallback lookup in new scenes
    public GameObject slotPrefab;
    public int slotCount = 12;
    public GameObject[] itemPrefabs; // optional starting items

    [Header("Slot Expansion")]
    [SerializeField] private int startingUnlockedSlots = 4;
    [SerializeField] private int maxUnlockedSlots = 12;

    [Header("Key Combination")]
    [SerializeField] private GameObject combinedPiece1And2Prefab;
    [SerializeField] private GameObject combinedPiece1And3Prefab;
    [SerializeField] private GameObject combinedPiece2And3Prefab;
    [SerializeField] private GameObject completedForestKeyPrefab;
    [SerializeField] private float secondSlotHighlightDuration = 0.25f;

    [Header("World Drop Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float dropDistance = 1.2f;

    private readonly List<Slot> spawnedSlots = new List<Slot>();
    private readonly List<GameObject> slotItemPrefabs = new List<GameObject>();
    private readonly List<int> slotQuantities = new List<int>();
    private readonly HashSet<string> collectedPickupIds = new HashSet<string>();
    private readonly HashSet<string> unlockedMapIds = new HashSet<string>();

    private int unlockedSlotCount;
    private int selectedSlotIndex = -1;
    private int combineSourceSlotIndex = -1;
    private bool isResolvingCombine = false;
    private bool hasInitializedData = false;

    public int UnlockedSlotCount => unlockedSlotCount;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            // dontdestroyonload only works on root objects
            if (transform.parent != null)
            {
                Debug.LogWarning($"[InventoryController] '{gameObject.name}' was child of '{transform.parent.name}'. detaching to root before dontdestroyonload.");
                transform.SetParent(null, true);
            }

            DontDestroyOnLoad(gameObject);
            EnsureDataListsSized();
            unlockedSlotCount = Mathf.Clamp(startingUnlockedSlots, 1, Mathf.Min(slotCount, maxUnlockedSlots));
            Debug.Log($"[InventoryController] initialized persistent instance #{GetInstanceID()} in scene '{gameObject.scene.name}' with {unlockedSlotCount}/{slotCount} unlocked slots.");
        }
        else if (Instance != this)
        {
            Debug.Log($"[InventoryController] destroying duplicate instance #{GetInstanceID()} in scene '{gameObject.scene.name}'. keeping #{Instance.GetInstanceID()}.");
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
        MapUIManager.Instance?.RefreshMapUI();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        int nonNullCount = GetNonNullItemCount();
        Debug.Log($"[InventoryController] onsceneloaded '{scene.name}' (mode={mode}) on instance #{GetInstanceID()}. stored items before rebuild: {nonNullCount}");
        StartCoroutine(RestoreSceneUIFrameDelayed(scene));
    }

    private IEnumerator RestoreSceneUIFrameDelayed(Scene scene)
    {
        // wait one frame so scene awake/start finishes first
        yield return null;

        ResolveSceneReferences();
        RebuildSlotsForCurrentScene();
        MapUIManager.Instance?.RefreshMapUI();
        Debug.Log($"[InventoryController] after rebuild in '{scene.name}': stored items={GetNonNullItemCount()}, spawnedSlots={spawnedSlots.Count}, panel={(inventoryPanel != null ? inventoryPanel.name : "NULL")}");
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

    public bool ExpandSlots(int additionalSlots)
    {
        if (additionalSlots <= 0) return false;

        int cap = Mathf.Min(slotCount, maxUnlockedSlots);
        if (unlockedSlotCount >= cap)
        {
            return false;
        }

        unlockedSlotCount = Mathf.Min(cap, unlockedSlotCount + additionalSlots);
        EnsureDataListsSized();
        RebuildSlotsForCurrentScene();
        InventoryMessagePopup.Instance?.Show($"Inventory expanded to {unlockedSlotCount} slots!");
        return true;
    }

    public void RebuildSlotsForCurrentScene()
    {
        CancelCombineSelection();
        EnsureDataListsSized();

        if (inventoryPanel == null && !string.IsNullOrEmpty(inventoryPanelName))
        {
            inventoryPanel = FindSceneObjectByNameIncludingInactive(inventoryPanelName);
        }

        if (inventoryPanel == null || slotPrefab == null)
        {
            Debug.LogWarning($"[InventoryController] missing inventoryPanel ({inventoryPanel}) or slotPrefab ({slotPrefab}) in current scene.");
            return;
        }

        for (int c = inventoryPanel.transform.childCount - 1; c >= 0; c--)
        {
            Destroy(inventoryPanel.transform.GetChild(c).gameObject);
        }

        spawnedSlots.Clear();

        int activeSlots = Mathf.Min(unlockedSlotCount, slotCount);
        for (int i = 0; i < activeSlots; i++)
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

    // called by worldpickup when pressing e or withdrawing from storage
    public bool AddItem(GameObject itemPrefabToAdd, int amount = 1)
    {
        EnsureDataListsSized();

        if (itemPrefabToAdd == null)
        {
            Debug.LogWarning("[InventoryController] additem was called with a null prefab.");
            return false;
        }

        if (itemPrefabToAdd.scene.IsValid())
        {
            Debug.LogWarning($"[InventoryController] rejected scene object '{itemPrefabToAdd.name}'. pass a project prefab asset instead.");
            return false;
        }

        if (amount <= 0) return false;

        ItemData incomingData = itemPrefabToAdd.GetComponentInChildren<ItemData>();
        int remaining = amount;
        int activeSlots = Mathf.Min(unlockedSlotCount, slotCount);

        // stack into matching slots first if stackable
        if (incomingData != null && incomingData.isStackable)
        {
            for (int i = 0; i < activeSlots; i++)
            {
                if (slotItemPrefabs[i] == null || slotQuantities[i] <= 0) continue;

                ItemData existingData = slotItemPrefabs[i].GetComponentInChildren<ItemData>();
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

                    Debug.Log($"[InventoryController] stacked '{itemPrefabToAdd.name}' into slot {i}. new qty={slotQuantities[i]} on instance #{GetInstanceID()}.");

                    if (remaining <= 0) return true;
                }
            }
        }

        // fill open slots for whatever is left
        for (int i = 0; i < activeSlots; i++)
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

                Debug.Log($"[InventoryController] added '{itemPrefabToAdd.name}' (qty={toPlace}, isSceneObj={itemPrefabToAdd.scene.IsValid()}) to slot {i} on instance #{GetInstanceID()}.");

                remaining -= toPlace;

                if (remaining <= 0) return true;
            }
        }

        if (remaining == amount)
        {
            Debug.Log("inventory is full!");
            InventoryMessagePopup.Instance?.Show("Inventory is full.");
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
            Debug.LogWarning($"[InventoryController] '{itemPrefab.name}' is a scene object, not a project prefab asset.");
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
        if (index < 0 || index >= spawnedSlots.Count || spawnedSlots[index] == null || spawnedSlots[index].currentItem == null)
        {
            selectedSlotIndex = -1;
            return;
        }

        selectedSlotIndex = index;
    }

    public void StartCombineWithSelectedSlot()
    {
        if (isResolvingCombine) return;

        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount || slotItemPrefabs[selectedSlotIndex] == null)
        {
            return;
        }

        CancelCombineSelection();
        combineSourceSlotIndex = selectedSlotIndex;

        if (combineSourceSlotIndex < spawnedSlots.Count && spawnedSlots[combineSourceSlotIndex] != null)
        {
            spawnedSlots[combineSourceSlotIndex].SetCombineHighlight(true);
        }
    }

    public bool TryHandleCombineSlotClick(int clickedIndex)
    {
        if (isResolvingCombine) return true;
        if (combineSourceSlotIndex < 0) return false;

        if (clickedIndex == combineSourceSlotIndex)
        {
            CancelCombineSelection();
            return true;
        }

        if (clickedIndex < 0 || clickedIndex >= slotCount || slotItemPrefabs[clickedIndex] == null)
        {
            CancelCombineSelection();
            return true;
        }

        StartCoroutine(HighlightSecondSlotAndCombine(combineSourceSlotIndex, clickedIndex));
        return true;
    }

    private IEnumerator HighlightSecondSlotAndCombine(int firstIndex, int secondIndex)
    {
        isResolvingCombine = true;

        if (secondIndex >= 0 && secondIndex < spawnedSlots.Count && spawnedSlots[secondIndex] != null)
        {
            spawnedSlots[secondIndex].FlashCombineHighlight(secondSlotHighlightDuration);
        }

        yield return new WaitForSeconds(secondSlotHighlightDuration);

        if (firstIndex >= 0 && firstIndex < spawnedSlots.Count && spawnedSlots[firstIndex] != null)
        {
            spawnedSlots[firstIndex].SetCombineHighlight(false);
        }

        combineSourceSlotIndex = -1;
        ResolvePairwiseCombine(firstIndex, secondIndex);
        isResolvingCombine = false;
    }

    private void ResolvePairwiseCombine(int slotA, int slotB)
    {
        if (slotA < 0 || slotA >= slotCount || slotB < 0 || slotB >= slotCount) return;
        if (slotItemPrefabs[slotA] == null || slotItemPrefabs[slotB] == null) return;

        ItemData dataA = slotItemPrefabs[slotA].GetComponentInChildren<ItemData>();
        ItemData dataB = slotItemPrefabs[slotB].GetComponentInChildren<ItemData>();

        if (dataA == null || dataB == null || string.IsNullOrEmpty(dataA.keyId) || string.IsNullOrEmpty(dataB.keyId))
        {
            InventoryMessagePopup.Instance?.Show("Nothing happened.");
            return;
        }

        string idA = dataA.keyId;
        string idB = dataB.keyId;

        bool aIsPiece = idA.StartsWith("forest_key_piece_");
        bool bIsPiece = idB.StartsWith("forest_key_piece_");
        bool aIsCombinedPiece = idA == "forest_key_combined_piece";
        bool bIsCombinedPiece = idB == "forest_key_combined_piece";

        // two distinct pieces make a pair
        if (aIsPiece && bIsPiece && idA != idB)
        {
            GameObject matchingPairPrefab = GetCombinedPrefabForPair(idA, idB);
            if (matchingPairPrefab == null)
            {
                Debug.LogWarning($"[InventoryController] missing combined piece prefab for pair '{idA}' + '{idB}'!");
                InventoryMessagePopup.Instance?.Show("Nothing happened.");
                return;
            }

            RemoveHigherSlotFirst(slotA, slotB);
            AddItem(matchingPairPrefab, 1);
            return;
        }

        // combined pair + last piece makes the completed key
        if ((aIsCombinedPiece && bIsPiece) || (bIsCombinedPiece && aIsPiece))
        {
            if (completedForestKeyPrefab == null)
            {
                Debug.LogWarning("[InventoryController] completedForestKeyPrefab is not assigned!");
                InventoryMessagePopup.Instance?.Show("Nothing happened.");
                return;
            }

            RemoveHigherSlotFirst(slotA, slotB);
            AddItem(completedForestKeyPrefab, 1);
            return;
        }

        InventoryMessagePopup.Instance?.Show("Nothing happened.");
    }

    private GameObject GetCombinedPrefabForPair(string idA, string idB)
    {
        bool has1 = idA == "forest_key_piece_1" || idB == "forest_key_piece_1";
        bool has2 = idA == "forest_key_piece_2" || idB == "forest_key_piece_2";
        bool has3 = idA == "forest_key_piece_3" || idB == "forest_key_piece_3";

        if (has1 && has2) return combinedPiece1And2Prefab;
        if (has1 && has3) return combinedPiece1And3Prefab;
        if (has2 && has3) return combinedPiece2And3Prefab;

        return null;
    }

    private void RemoveHigherSlotFirst(int slotA, int slotB)
    {
        if (slotA > slotB)
        {
            RemoveFromSlot(slotA, 1);
            RemoveFromSlot(slotB, 1);
        }
        else
        {
            RemoveFromSlot(slotB, 1);
            RemoveFromSlot(slotA, 1);
        }
    }

    private void CancelCombineSelection()
    {
        if (combineSourceSlotIndex >= 0 && combineSourceSlotIndex < spawnedSlots.Count && spawnedSlots[combineSourceSlotIndex] != null)
        {
            spawnedSlots[combineSourceSlotIndex].SetCombineHighlight(false);
        }
        combineSourceSlotIndex = -1;
    }

    public bool HasKeys(string targetKeyId, int requiredAmount)
    {
        if (string.IsNullOrEmpty(targetKeyId) || requiredAmount <= 0) return false;

        int total = 0;
        for (int i = 0; i < slotCount; i++)
        {
            if (slotItemPrefabs[i] == null || slotQuantities[i] <= 0) continue;
            ItemData data = slotItemPrefabs[i].GetComponentInChildren<ItemData>();
            if (data != null && data.keyId == targetKeyId)
            {
                total += slotQuantities[i];
                if (total >= requiredAmount) return true;
            }
        }

        return false;
    }

    public bool ConsumeKey(string targetKeyId, int amountToRemove)
    {
        if (!HasKeys(targetKeyId, amountToRemove)) return false;

        int remaining = amountToRemove;
        for (int i = 0; i < slotCount && remaining > 0; i++)
        {
            if (slotItemPrefabs[i] == null || slotQuantities[i] <= 0) continue;
            ItemData data = slotItemPrefabs[i].GetComponentInChildren<ItemData>();
            if (data == null || data.keyId != targetKeyId) continue;

            int take = Mathf.Min(slotQuantities[i], remaining);
            RemoveFromSlot(i, take);
            remaining -= take;
        }

        return remaining == 0;
    }

    // hooked to the "use" ui button; keeps keys unless consumeKeyOnUnlock is true
    public void UseSelectedItem()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount) return;
        if (slotItemPrefabs[selectedSlotIndex] == null) return;

        int slotToConsume = selectedSlotIndex;
        ItemData data = slotItemPrefabs[slotToConsume].GetComponentInChildren<ItemData>();

        if (data != null && !string.IsNullOrEmpty(data.keyId))
        {
            if (data.keyId.StartsWith("forest_key_piece_") || data.keyId == "forest_key_combined_piece")
            {
                InventoryMessagePopup.Instance?.Show("Nothing happened.");
                return;
            }

            if (data.keyId == "forest_key")
            {
                if (WestGateLock.ActiveGateInRange == null)
                {
                    InventoryMessagePopup.Instance?.Show("You can't use the item here.");
                    return;
                }

                WestGateLock.ActiveGateInRange.UnlockWithKey();
                return;
            }

            EnterDoors door = EnterDoors.ActiveDoorInRange;
            if (door == null || !door.IsEffectivelyLocked)
            {
                InventoryMessagePopup.Instance?.Show("You can't use the item here.");
                return;
            }

            bool unlocked = door.TryUnlockWithKey(data.keyId);
            if (!unlocked)
            {
                InventoryMessagePopup.Instance?.Show("Nothing happened.");
                return;
            }

            if (door.ConsumeKeyOnUnlock)
            {
                RemoveFromSlot(slotToConsume, 1);
            }

            return;
        }

        if (data != null)
        {
            Debug.Log($"[InventoryController] UseSelectedItem '{data.itemName}': isInventoryExpansion={data.isInventoryExpansion}, slotsToAddOnUse={data.slotsToAddOnUse}, unlocked={unlockedSlotCount}/{Mathf.Min(slotCount, maxUnlockedSlots)}");
        }

        if (data != null && data.isInventoryExpansion)
        {
            int slotsToGain = Mathf.Max(1, data.slotsToAddOnUse);
            bool expanded = ExpandSlots(slotsToGain);

            if (!expanded)
            {
                InventoryMessagePopup.Instance?.Show("Nothing happened.");
                return;
            }

            RemoveFromSlot(slotToConsume, 1);
            return;
        }

        if (data != null)
        {
            Debug.Log($"used {data.itemName}");
        }

        RemoveFromSlot(slotToConsume, 1);
    }

    // hooked to the "drop" ui button
    public void DropSelectedItem()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount) return;
        if (slotItemPrefabs[selectedSlotIndex] == null) return;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        GameObject uiPrefabToDrop = slotItemPrefabs[selectedSlotIndex];
        ItemData data = uiPrefabToDrop.GetComponentInChildren<ItemData>();

        if (data != null && data.worldPrefab != null && playerTransform != null)
        {
            Vector3 dropPos = playerTransform.position + (Vector3)(playerTransform.up * dropDistance);
            GameObject dropped = Instantiate(data.worldPrefab, dropPos, Quaternion.identity);
            Debug.Log($"[InventoryController] dropped '{dropped.name}' at {dropPos} with ui prefab '{uiPrefabToDrop.name}'.");

            if (dropped.TryGetComponent(out WorldPickup pickup))
            {
                pickup.SetItem(uiPrefabToDrop, 1);
            }
        }
        else
        {
            Debug.LogWarning($"[InventoryController] drop skipped world spawn: data={(data != null)}, worldPrefab={(data?.worldPrefab != null)}, player={(playerTransform != null)}");
        }

        ConsumeOneFromSelectedSlot();
    }

    private void ConsumeOneFromSelectedSlot()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slotCount) return;
        RemoveFromSlot(selectedSlotIndex, 1);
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

    public bool IsMapUnlocked(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return false;
        return unlockedMapIds.Contains(mapId.Trim());
    }

    public void MarkMapUnlocked(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return;
        unlockedMapIds.Add(mapId.Trim());
    }

    public IEnumerable<string> GetUnlockedMapIds()
    {
        return unlockedMapIds;
    }

    public void ClearUnlockedMaps()
    {
        unlockedMapIds.Clear();
    }

    public void WriteToSaveData(SaveData data)
    {
        if (data == null) return;

        EnsureDataListsSized();
        data.unlockedSlotCount = unlockedSlotCount;
        data.slotPrefabNames.Clear();
        data.slotQuantities.Clear();
        data.collectedPickupIds.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            GameObject prefab = i < slotItemPrefabs.Count ? slotItemPrefabs[i] : null;
            int qty = i < slotQuantities.Count ? slotQuantities[i] : 0;

            data.slotPrefabNames.Add(prefab != null ? prefab.name : string.Empty);
            data.slotQuantities.Add(prefab != null && qty > 0 ? qty : 0);
        }

        foreach (string id in collectedPickupIds)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                data.collectedPickupIds.Add(id);
            }
        }
    }

    public void LoadFromSaveData(SaveData data, GameObject[] knownItemPrefabs)
    {
        if (data == null) return;

        EnsureDataListsSized();

        int cap = Mathf.Min(slotCount, maxUnlockedSlots);
        unlockedSlotCount = Mathf.Clamp(data.unlockedSlotCount > 0 ? data.unlockedSlotCount : startingUnlockedSlots, 1, cap);

        Dictionary<string, GameObject> lookup = new Dictionary<string, GameObject>();

        if (itemPrefabs != null)
        {
            foreach (GameObject p in itemPrefabs)
            {
                if (p != null && !lookup.ContainsKey(p.name))
                    lookup.Add(p.name, p);
            }
        }

        if (knownItemPrefabs != null)
        {
            foreach (GameObject p in knownItemPrefabs)
            {
                if (p != null && !lookup.ContainsKey(p.name))
                    lookup.Add(p.name, p);
            }
        }

        if (combinedPiece1And2Prefab != null && !lookup.ContainsKey(combinedPiece1And2Prefab.name))
            lookup.Add(combinedPiece1And2Prefab.name, combinedPiece1And2Prefab);
        if (combinedPiece1And3Prefab != null && !lookup.ContainsKey(combinedPiece1And3Prefab.name))
            lookup.Add(combinedPiece1And3Prefab.name, combinedPiece1And3Prefab);
        if (combinedPiece2And3Prefab != null && !lookup.ContainsKey(combinedPiece2And3Prefab.name))
            lookup.Add(combinedPiece2And3Prefab.name, combinedPiece2And3Prefab);
        if (completedForestKeyPrefab != null && !lookup.ContainsKey(completedForestKeyPrefab.name))
            lookup.Add(completedForestKeyPrefab.name, completedForestKeyPrefab);

        for (int i = 0; i < slotCount; i++)
        {
            slotItemPrefabs[i] = null;
            slotQuantities[i] = 0;

            if (data.slotPrefabNames != null && data.slotQuantities != null &&
                i < data.slotPrefabNames.Count && i < data.slotQuantities.Count)
            {
                string prefabName = data.slotPrefabNames[i];
                int qty = data.slotQuantities[i];

                if (!string.IsNullOrEmpty(prefabName) && qty > 0 && lookup.TryGetValue(prefabName, out GameObject matchedPrefab))
                {
                    slotItemPrefabs[i] = matchedPrefab;
                    slotQuantities[i] = qty;
                }
            }
        }

        collectedPickupIds.Clear();
        if (data.collectedPickupIds != null)
        {
            foreach (string id in data.collectedPickupIds)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    collectedPickupIds.Add(id);
                }
            }
        }

        hasInitializedData = true;
        RebuildSlotsForCurrentScene();
        MapUIManager.Instance?.RefreshMapUI();
    }
}