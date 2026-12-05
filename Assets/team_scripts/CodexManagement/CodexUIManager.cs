using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CodexUIManager : MonoBehaviour
{
    public static CodexUIManager Instance { get; private set; }

    [Header("Tab & Slot Container")]
    [SerializeField] private GameObject codexTabPanel;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private CodexSlot slotTemplatePrefab;

    [Header("Right-Side Display Box")]
    [SerializeField] private ScrollRect displayScrollRect;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    private readonly List<CodexSlot> spawnedSlots = new List<CodexSlot>();
    private CodexSlot currentSelectedSlot;
    private bool wasTabActiveLastFrame;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        wasTabActiveLastFrame = codexTabPanel != null && codexTabPanel.activeInHierarchy;
        RefreshSlots(GetTopEntry());
        HighlightCurrentSlot();
    }

    private void Update()
    {
        bool isTabActiveNow = codexTabPanel != null && codexTabPanel.activeInHierarchy;
        if (isTabActiveNow && !wasTabActiveLastFrame)
        {
            RefreshSlots(GetTopEntry());
            HighlightCurrentSlot();
        }
        wasTabActiveLastFrame = isTabActiveNow;
    }

    public void SetTabVisible(bool visible)
    {
        if (codexTabPanel != null)
        {
            codexTabPanel.SetActive(visible);
        }

        wasTabActiveLastFrame = codexTabPanel != null && codexTabPanel.activeInHierarchy;

        if (visible)
        {
            RefreshSlots(GetTopEntry());
            HighlightCurrentSlot();
        }
    }

    public void RefreshSlots(CodexEntryData highlightEntry)
    {
        if (slotContainer == null || slotTemplatePrefab == null || CodexManager.Instance == null)
        {
            return;
        }

        if (slotContainer.gameObject.scene.name == null)
        {
            Debug.LogWarning("[CodexUIManager] slotContainer is not a scene object; skipping slot refresh.", this);
            return;
        }

        for (int i = slotContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = slotContainer.GetChild(i);
            if (child != null && child.gameObject.scene.name != null)
            {
                Destroy(child.gameObject);
            }
        }
        spawnedSlots.Clear();
        currentSelectedSlot = null;

        IReadOnlyList<CodexEntryData> entries = CodexManager.Instance.UnlockedEntries;
        CodexEntryData entryToSelect = highlightEntry != null ? highlightEntry : GetTopEntry();
        CodexSlot slotToSelect = null;

        for (int i = 0; i < entries.Count; i++)
        {
            CodexEntryData entry = entries[i];
            if (entry == null) continue;

            CodexSlot slot = Instantiate(slotTemplatePrefab, slotContainer);
            slot.name = $"CodexSlot_{i}_{entry.GetDisplayTitle()}";

            slot.Bind(entry, this, entry.slotVisualPrefab);
            spawnedSlots.Add(slot);

            if (entryToSelect != null && entry == entryToSelect && slotToSelect == null)
            {
                slotToSelect = slot;
            }
        }

        if (slotContainer is RectTransform containerRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
        }

        if (entryToSelect != null && slotToSelect != null)
        {
            SelectEntry(entryToSelect, slotToSelect);
        }
        else
        {
            ClearDisplayBox();
        }
    }

    public void SelectEntry(CodexEntryData entry, CodexSlot clickedSlot)
    {
        if (entry == null)
        {
            ClearDisplayBox();
            return;
        }

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
            {
                spawnedSlots[i].SetSelected(spawnedSlots[i] == clickedSlot);
            }
        }

        currentSelectedSlot = clickedSlot;
        if (currentSelectedSlot != null)
        {
            currentSelectedSlot.SetSelected(true);
        }

        if (titleText != null)
        {
            titleText.text = entry.GetDisplayTitle();
        }

        if (bodyText != null)
        {
            bodyText.text = entry.GetBodyText();
        }

        ResetScrollPosition();
    }

    public void OpenAndShowEntry(CodexEntryData entry)
    {
        if (codexTabPanel != null && !codexTabPanel.activeSelf)
        {
            codexTabPanel.SetActive(true);
        }

        wasTabActiveLastFrame = codexTabPanel != null && codexTabPanel.activeInHierarchy;

        if (entry == null)
        {
            CodexEntryData topEntry = GetTopEntry();
            if (topEntry != null)
            {
                RefreshSlots(topEntry);
                HighlightCurrentSlot();
            }
            else
            {
                ClearDisplayBox();
            }
            return;
        }

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null && spawnedSlots[i].EntryData == entry)
            {
                SelectEntry(entry, spawnedSlots[i]);
                return;
            }
        }

        RefreshSlots(entry);
        HighlightCurrentSlot();
    }

    public void ClearDisplayBox()
    {
        if (titleText != null)
        {
            titleText.text = string.Empty;
        }

        if (bodyText != null)
        {
            bodyText.text = string.Empty;
        }

        ResetScrollPosition();
    }

    private void ResetScrollPosition()
    {
        if (displayScrollRect == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        if (displayScrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(displayScrollRect.content);
        }

        displayScrollRect.StopMovement();
        displayScrollRect.verticalNormalizedPosition = 1f;
    }

    private void HighlightCurrentSlot()
    {
        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
            {
                spawnedSlots[i].SetSelected(spawnedSlots[i] == currentSelectedSlot);
            }
        }
    }

    private CodexEntryData GetTopEntry()
    {
        if (CodexManager.Instance == null || CodexManager.Instance.UnlockedEntries.Count == 0)
        {
            return null;
        }

        return CodexManager.Instance.UnlockedEntries[0];
    }
}