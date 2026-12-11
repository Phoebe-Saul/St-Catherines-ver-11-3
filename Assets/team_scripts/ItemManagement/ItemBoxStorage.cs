using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StoredSlot
{
    public ItemData item;
    public GameObject uiPrefab; // keep the ui prefab so withdrawing passes a valid prefab to inventory
    public GameObject worldPrefab;
    public int quantity;
}

public class ItemBoxStorage : MonoBehaviour
{
    public static ItemBoxStorage Instance { get; private set; }

    [SerializeField] private int maxSlots = 36;
    public List<StoredSlot> storedItems = new List<StoredSlot>();

    public event Action OnStorageChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool DepositItem(ItemData item, int amount = 1, GameObject uiPrefab = null)
    {
        if (item == null || amount <= 0) return false;

        GameObject resolvedUiPrefab = uiPrefab != null ? uiPrefab : item.gameObject;
        GameObject resolvedWorldPrefab = item.worldPrefab;

        if (item.isStackable)
        {
            foreach (StoredSlot slot in storedItems)
            {
                if (slot.item == item && slot.quantity < item.maxStackSize)
                {
                    int spaceLeft = item.maxStackSize - slot.quantity;
                    int toAdd = Mathf.Min(spaceLeft, amount);
                    slot.quantity += toAdd;
                    if (slot.uiPrefab == null) slot.uiPrefab = resolvedUiPrefab;
                    if (slot.worldPrefab == null) slot.worldPrefab = resolvedWorldPrefab;
                    amount -= toAdd;

                    if (amount <= 0)
                    {
                        OnStorageChanged?.Invoke();
                        return true;
                    }
                }
            }
        }

        while (amount > 0)
        {
            if (storedItems.Count >= maxSlots)
            {
                OnStorageChanged?.Invoke();
                return false;
            }

            int stackAmount = item.isStackable ? Mathf.Min(item.maxStackSize, amount) : 1;
            storedItems.Add(new StoredSlot
            {
                item = item,
                uiPrefab = resolvedUiPrefab,
                worldPrefab = resolvedWorldPrefab,
                quantity = stackAmount
            });
            amount -= stackAmount;
        }

        OnStorageChanged?.Invoke();
        return true;
    }

    public bool WithdrawItem(int slotIndex, out StoredSlot withdrawn)
    {
        withdrawn = null;
        if (slotIndex < 0 || slotIndex >= storedItems.Count) return false;

        withdrawn = storedItems[slotIndex];
        storedItems.RemoveAt(slotIndex);
        OnStorageChanged?.Invoke();
        return true;
    }
}