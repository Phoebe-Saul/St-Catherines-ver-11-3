using System.Collections.Generic;
using UnityEngine;

public class CodexManager : MonoBehaviour
{
    public static CodexManager Instance { get; private set; }

    [SerializeField] private List<CodexEntryData> startingUnlockedEntries = new List<CodexEntryData>();

    private readonly List<CodexEntryData> unlockedEntries = new List<CodexEntryData>();
    private readonly HashSet<string> unlockedKeys = new HashSet<string>();

    public IReadOnlyList<CodexEntryData> UnlockedEntries => unlockedEntries;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        foreach (CodexEntryData entry in startingUnlockedEntries)
        {
            UnlockEntry(entry, openViewer: false, refreshUI: false);
        }

        if (CodexUIManager.Instance != null)
        {
            CodexUIManager.Instance.RefreshSlots(unlockedEntries.Count > 0 ? unlockedEntries[0] : null);
        }
    }

    public void UnlockEntry(CodexEntryData entry, bool openViewer = true, bool refreshUI = true)
    {
        if (entry == null)
        {
            return;
        }

        string key = GetKey(entry);
        if (unlockedKeys.Contains(key))
        {
            if (openViewer && CodexUIManager.Instance != null)
            {
                CodexUIManager.Instance.OpenAndShowEntry(entry);
            }
            return;
        }

        unlockedKeys.Add(key);
        unlockedEntries.Add(entry);

        if (CodexUIManager.Instance != null)
        {
            if (refreshUI)
            {
                CodexUIManager.Instance.RefreshSlots(entry);
            }

            if (openViewer)
            {
                CodexUIManager.Instance.OpenAndShowEntry(entry);
            }
        }
    }

    public bool IsUnlocked(CodexEntryData entry)
    {
        return entry != null && unlockedKeys.Contains(GetKey(entry));
    }

    private static string GetKey(CodexEntryData entry)
    {
        return !string.IsNullOrWhiteSpace(entry.entryId)
            ? entry.entryId.Trim()
            : entry.GetDisplayTitle();
    }
}