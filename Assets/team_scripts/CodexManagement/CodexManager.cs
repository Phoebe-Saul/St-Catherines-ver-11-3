using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class CodexManager : MonoBehaviour
{
    public static CodexManager Instance { get; private set; }

    [Header("Starting Entries (Optional)")]
    [SerializeField] private List<CodexEntryData> initialUnlockedEntries = new List<CodexEntryData>();

    private readonly List<CodexEntryData> unlockedEntries = new List<CodexEntryData>();
    private readonly HashSet<string> collectedPickupIds = new HashSet<string>();

    private Transform snapshotHolder;

    public IReadOnlyList<CodexEntryData> UnlockedEntries => unlockedEntries;

    public event Action<CodexEntryData> OnEntryUnlocked;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            EnsureSnapshotHolder();
            InitializeStartingEntries();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void EnsureSnapshotHolder()
    {
        if (snapshotHolder != null) return;

        GameObject holderObj = new GameObject("CodexUnlockedSnapshots");
        holderObj.transform.SetParent(transform);
        holderObj.SetActive(false);
        snapshotHolder = holderObj.transform;
    }

    private void InitializeStartingEntries()
    {
        for (int i = 0; i < initialUnlockedEntries.Count; i++)
        {
            CodexEntryData entry = initialUnlockedEntries[i];
            if (entry != null && !IsEntryUnlocked(entry))
            {
                CodexEntryData persistentCopy = CreatePersistentSnapshot(entry);
                unlockedEntries.Add(persistentCopy);
            }
        }
    }

    public bool IsEntryUnlocked(CodexEntryData entry)
    {
        if (entry == null)
        {
            return false;
        }

        return GetStoredEntry(entry) != null;
    }

    public bool UnlockEntry(CodexEntryData entry, bool openViewer = false)
    {
        if (entry == null)
        {
            Debug.LogWarning("[CodexManager] Tried to unlock a null CodexEntryData.");
            return false;
        }

        CodexEntryData existing = GetStoredEntry(entry);
        bool newlyUnlocked = false;
        CodexEntryData resolvedEntry;

        if (existing == null)
        {
            resolvedEntry = CreatePersistentSnapshot(entry);
            unlockedEntries.Add(resolvedEntry);
            newlyUnlocked = true;
            OnEntryUnlocked?.Invoke(resolvedEntry);
        }
        else
        {
            resolvedEntry = existing;
        }

        if (CodexUIManager.Instance != null)
        {
            if (openViewer)
            {
                CodexUIManager.Instance.OpenAndShowEntry(resolvedEntry);
            }
            else if (newlyUnlocked)
            {
                CodexUIManager.Instance.RefreshSlots(resolvedEntry);
            }
        }

        return newlyUnlocked;
    }

    private CodexEntryData CreatePersistentSnapshot(CodexEntryData source)
    {
        EnsureSnapshotHolder();

        GameObject entryObj = new GameObject($"Snapshot_{source.GetDisplayTitle()}");
        entryObj.transform.SetParent(snapshotHolder);

        CodexEntryData copy = entryObj.AddComponent<CodexEntryData>();
        copy.entryId = source.entryId;
        copy.entryTitle = source.entryTitle;
        copy.slotVisualPrefab = source.slotVisualPrefab;
        copy.sourceTextFile = source.sourceTextFile;
        copy.inspectorBodyText = source.inspectorBodyText;

        FieldInfo preferField = typeof(CodexEntryData).GetField(
            "preferTextAssetOverInspector",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        );
        if (preferField != null)
        {
            preferField.SetValue(copy, preferField.GetValue(source));
        }

        return copy;
    }

    public bool IsPickupCollected(string id)
    {
        return !string.IsNullOrWhiteSpace(id) && collectedPickupIds.Contains(id);
    }

    public void MarkPickupCollected(string id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            collectedPickupIds.Add(id);
        }
    }

    public List<string> GetCollectedPickupIds()
    {
        return new List<string>(collectedPickupIds);
    }

    public void RestoreCollectedPickupIds(IEnumerable<string> ids)
    {
        collectedPickupIds.Clear();
        if (ids == null) return;

        foreach (string id in ids)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                collectedPickupIds.Add(id);
            }
        }
    }

    public void ClearAllProgress()
    {
        unlockedEntries.Clear();
        collectedPickupIds.Clear();

        if (snapshotHolder != null)
        {
            for (int i = snapshotHolder.childCount - 1; i >= 0; i--)
            {
                Destroy(snapshotHolder.GetChild(i).gameObject);
            }
        }

        InitializeStartingEntries();

        if (CodexUIManager.Instance != null)
        {
            CodexUIManager.Instance.RefreshSlots(null);
        }
    }

    private CodexEntryData GetStoredEntry(CodexEntryData entry)
    {
        if (entry == null) return null;

        bool hasId = !string.IsNullOrWhiteSpace(entry.entryId);
        string targetTitle = entry.GetDisplayTitle();

        for (int i = 0; i < unlockedEntries.Count; i++)
        {
            CodexEntryData stored = unlockedEntries[i];
            if (stored == null) continue;

            if (stored == entry)
            {
                return stored;
            }

            if (hasId && !string.IsNullOrWhiteSpace(stored.entryId) && stored.entryId == entry.entryId)
            {
                return stored;
            }

            if (!hasId && stored.GetDisplayTitle() == targetTitle)
            {
                return stored;
            }
        }

        return null;
    }
}