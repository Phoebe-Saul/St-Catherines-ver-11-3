using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CodexUIManager : MonoBehaviour
{
    public static CodexUIManager Instance { get; private set; }

    [Header("Prefab Asset")]
    [SerializeField] private GameObject slotButtonPrefab;

    [Header("Scene UI References")]
    [SerializeField] private GameObject codexPageRoot;
    [SerializeField] private GameObject codexTabPanel;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private ScrollRect displayScrollRect;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    private readonly List<CodexSlot> spawnedSlots = new List<CodexSlot>();
    private CodexEntryData selectedEntry;
    private CodexSlot selectedSlot;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        RefreshSlots(selectedEntry);
    }

    private void Start()
    {
        ClearDisplay();
        RefreshSlots(selectedEntry);
    }

    public void SetTabVisible(bool visible)
    {
        if (codexTabPanel != null)
        {
            codexTabPanel.SetActive(visible);
        }

        if (visible)
        {
            RefreshSlots(selectedEntry);
        }
    }

    public void RefreshSlots(CodexEntryData entryToSelect)
    {
        if (slotContainer == null || slotButtonPrefab == null || CodexManager.Instance == null)
        {
            return;
        }

        for (int i = spawnedSlots.Count - 1; i >= 0; i--)
        {
            if (spawnedSlots[i] != null)
            {
                Destroy(spawnedSlots[i].gameObject);
            }
        }
        spawnedSlots.Clear();
        selectedSlot = null;

        CodexSlot slotToSelect = null;
        IReadOnlyList<CodexEntryData> entries = CodexManager.Instance.UnlockedEntries;

        for (int i = 0; i < entries.Count; i++)
        {
            CodexEntryData entry = entries[i];
            if (entry == null) continue;

            GameObject slotObj = Instantiate(slotButtonPrefab, slotContainer);
            CodexSlot slot = slotObj.GetComponent<CodexSlot>();

            if (slot != null)
            {
                slot.Bind(entry, this, entry.slotVisualPrefab);
                spawnedSlots.Add(slot);

                if (entryToSelect != null && AreSameEntry(entry, entryToSelect))
                {
                    slotToSelect = slot;
                }
            }
            else
            {
                spawnedSlots.Add(null);

                Button button = slotObj.GetComponentInChildren<Button>(true);
                if (button != null)
                {
                    CodexEntryData capturedEntry = entry;
                    button.onClick.AddListener(() => SelectEntry(capturedEntry, null));
                }

                TMP_Text label = slotObj.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = entry.GetDisplayTitle();
                }
            }
        }

        if (entryToSelect != null)
        {
            SelectEntry(entryToSelect, slotToSelect);
        }
        else if (spawnedSlots.Count > 0 && spawnedSlots[0] != null)
        {
            SelectEntry(spawnedSlots[0].EntryData, spawnedSlots[0]);
        }
    }

    public void OpenAndShowEntry(CodexEntryData entry)
    {
        if (codexPageRoot != null)
        {
            codexPageRoot.SetActive(true);
        }

        if (codexTabPanel != null)
        {
            codexTabPanel.SetActive(true);
        }

        RefreshSlots(entry);
    }

    public void SelectEntry(CodexEntryData entry)
    {
        CodexSlot matchingSlot = FindSlotForEntry(entry);
        SelectEntry(entry, matchingSlot);
    }

    public void SelectEntry(CodexEntryData entry, CodexSlot clickedSlot)
    {
        selectedEntry = entry;

        if (clickedSlot == null && entry != null)
        {
            clickedSlot = FindSlotForEntry(entry);
        }

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            CodexSlot slot = spawnedSlots[i];
            if (slot != null)
            {
                slot.SetSelected(slot == clickedSlot);
            }
        }

        selectedSlot = clickedSlot;

        if (entry == null)
        {
            ClearDisplay();
            return;
        }

        if (titleText != null)
        {
            titleText.text = entry.GetDisplayTitle();
        }

        if (bodyText != null)
        {
            bodyText.text = entry.GetBodyText();
        }

        ResetScrollPosition(displayScrollRect);
    }

    public void ClearDisplay()
    {
        if (titleText != null)
        {
            titleText.text = "";
        }

        if (bodyText != null)
        {
            bodyText.text = "Select a codex entry to read.";
        }
    }

    private CodexSlot FindSlotForEntry(CodexEntryData entry)
    {
        if (entry == null) return null;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            CodexSlot slot = spawnedSlots[i];
            if (slot == null || slot.EntryData == null) continue;

            if (AreSameEntry(slot.EntryData, entry))
            {
                return slot;
            }
        }

        return null;
    }

    private static bool AreSameEntry(CodexEntryData a, CodexEntryData b)
    {
        if (a == null || b == null) return false;
        if (a == b) return true;

        if (!string.IsNullOrWhiteSpace(a.entryId) && !string.IsNullOrWhiteSpace(b.entryId))
        {
            return a.entryId == b.entryId;
        }

        return a.GetDisplayTitle() == b.GetDisplayTitle();
    }

    private void ResetScrollPosition(ScrollRect scrollRect)
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        if (scrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        }
        scrollRect.verticalNormalizedPosition = 1f;
    }
}