using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public Vector3 playerPosition;
    public string sceneName; // for opening saves in different scenes
    public string savedTimestamp;

    public int currentHealth = 100;
    public int maxHealth = 100;

    public int unlockedSlotCount = 4;
    public List<string> slotPrefabNames = new List<string>();
    public List<int> slotQuantities = new List<int>();
    public List<string> collectedPickupIds = new List<string>();
}