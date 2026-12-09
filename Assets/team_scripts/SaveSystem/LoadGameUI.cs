using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LoadGameUI : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("Root object of this Load Game panel.")]
    [SerializeField] private GameObject panelRoot;
    [Tooltip("Optional parent menu to re-enable when closing this Load panel (leave None when PauseController manages pauseButtonsPanel).")]
    [SerializeField] private GameObject parentMenuRoot;
    [Tooltip("Optional message or status text (such as LoadGameMessageText).")]
    [SerializeField] private TMP_Text messageText;

    [Header("Shared Buttons")]
    [SerializeField] private Button loadSelectedButton;
    [SerializeField] private Button backButton;

    [Header("Memory Card Cells (Prefab Spawn)")]
    [SerializeField] private int slotCount = 4;
    [Tooltip("Prefab containing SaveSlotCellUI. Leave Slot Cells empty to spawn from this prefab.")]
    [SerializeField] private SaveSlotCellUI slotCellPrefab;
    [Tooltip("Parent container where spawned slot cells are placed.")]
    [SerializeField] private Transform cellsContainer;
    [Tooltip("Optional manual list of SaveSlotCellUI items. Leave empty when spawning from Slot Cell Prefab.")]
    [SerializeField] private List<SaveSlotCellUI> slotCells = new List<SaveSlotCellUI>();

    [Header("Time Scale Behavior")]
    [Tooltip("Keep false when PauseController already controls Time.timeScale during gameplay. Set true if used standalone.")]
    [SerializeField] private bool pauseGameplayWhileOpen = false;

    private int selectedSlotIndex = 0;
    private bool isOpen;
    private bool cellsBuilt;

    private void Awake()
    {
        if (panelRoot == null)
        {
            panelRoot = gameObject;
        }

        if (loadSelectedButton != null)
        {
            loadSelectedButton.onClick.AddListener(() => LoadFromSlot(selectedSlotIndex));
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(CloseLoadPanel);
        }

        BuildCellsIfNeeded();
        panelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (isOpen && pauseGameplayWhileOpen)
        {
            Time.timeScale = 1f;
            isOpen = false;
        }
    }

    private void BuildCellsIfNeeded()
    {
        if (cellsBuilt) return;

        int targetCount = Mathf.Max(1, slotCount);

        if (slotCells.Count == 0 && slotCellPrefab != null && cellsContainer != null)
        {
            for (int i = cellsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(cellsContainer.GetChild(i).gameObject);
            }

            for (int i = 0; i < targetCount; i++)
            {
                SaveSlotCellUI cell = Instantiate(slotCellPrefab, cellsContainer);
                cell.name = $"LoadSlotCell_{i + 1:00}";
                slotCells.Add(cell);
            }
        }

        for (int i = 0; i < slotCells.Count; i++)
        {
            bool withinCount = i < targetCount;
            if (slotCells[i] != null)
            {
                slotCells[i].gameObject.SetActive(withinCount);
                if (withinCount)
                {
                    slotCells[i].InitializeForLoadOnly(i, this);
                }
            }
        }

        cellsBuilt = true;
    }

    public void OpenLoadPanel()
    {
        BuildCellsIfNeeded();

        if (parentMenuRoot != null)
        {
            parentMenuRoot.SetActive(false);
        }

        panelRoot.SetActive(true);
        isOpen = true;
        SetMessage("Select a save slot to load.");
        RefreshSlots();

        if (pauseGameplayWhileOpen)
        {
            Time.timeScale = 0f;
        }
    }

    public void CloseLoadPanel()
    {
        panelRoot.SetActive(false);
        isOpen = false;

        if (parentMenuRoot != null)
        {
            parentMenuRoot.SetActive(true);
        }
        else if (pauseGameplayWhileOpen)
        {
            Time.timeScale = 1f;
        }
    }

    public void SelectSlot(int slotIndex)
    {
        int activeCount = Mathf.Min(Mathf.Max(1, slotCount), slotCells.Count);
        if (slotIndex < 0 || slotIndex >= activeCount) return;

        selectedSlotIndex = slotIndex;
        RefreshSlots();
    }

    public void RefreshSlots()
    {
        BuildCellsIfNeeded();

        int activeCount = Mathf.Min(Mathf.Max(1, slotCount), slotCells.Count);
        if (activeCount <= 0) return;

        if (selectedSlotIndex < 0 || selectedSlotIndex >= activeCount)
        {
            selectedSlotIndex = 0;
        }

        SaveController controller = SaveController.Instance;

        for (int i = 0; i < activeCount; i++)
        {
            if (slotCells[i] == null) continue;
            slotCells[i].gameObject.SetActive(true);
            SaveData data = controller != null ? controller.ReadSlotData(i) : null;
            slotCells[i].Refresh(data, i == selectedSlotIndex);
        }

        if (loadSelectedButton != null)
        {
            loadSelectedButton.interactable = controller != null && controller.HasSaveSlot(selectedSlotIndex);
        }
    }

    public void LoadFromSlot(int slotIndex)
    {
        if (SaveController.Instance == null || !SaveController.Instance.HasSaveSlot(slotIndex))
        {
            SetMessage($"DATA {slotIndex + 1:00} is empty.");
            return;
        }

        Time.timeScale = 1f;
        PauseController.SetPause(false);

        isOpen = false;
        panelRoot.SetActive(false);

        if (parentMenuRoot != null)
        {
            parentMenuRoot.SetActive(false);
        }

        SaveController.Instance.LoadFromSlot(slotIndex);
    }

    private void SetMessage(string text)
    {
        if (messageText != null)
        {
            messageText.text = text;
        }
    }
}