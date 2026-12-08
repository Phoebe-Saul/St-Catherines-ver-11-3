using System;
using UnityEngine;

public class InventoryCapacity : MonoBehaviour
{
    [Header("Slot Capacity")]
    [SerializeField] private int startingSlots = 4;
    [SerializeField] private int maxSlots = 12;

    public int UnlockedSlots { get; private set; }

    public event Action<int> OnCapacityChanged;

    private void Awake()
    {
        UnlockedSlots = Mathf.Clamp(startingSlots, 0, maxSlots);
    }

    public bool ExpandSlots(int additionalSlots)
    {
        if (additionalSlots <= 0 || UnlockedSlots >= maxSlots)
            return false;

        UnlockedSlots = Mathf.Min(maxSlots, UnlockedSlots + additionalSlots);
        OnCapacityChanged?.Invoke(UnlockedSlots);
        Debug.Log("Inventory slots unlocked: " + UnlockedSlots);
        return true;
    }
}