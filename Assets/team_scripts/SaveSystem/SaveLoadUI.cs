using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SaveLoadUI : MonoBehaviour
{
    [Header("Panel & Shared Buttons")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button closeButton;

    [Header("Memory Card Cells (4 Slots)")]
    [SerializeField] private int slotCount = 4;
    [Tooltip("Assign your 4 SaveSlotCellUI items in order, or leave empty to spawn 4 from slotCellPrefab.")]
    [SerializeField] private List<SaveSlotCellUI> slotCells = new List<SaveSlotCellUI>();
    [SerializeField] private Transform cellsContainer;
    [SerializeField] private SaveSlotCellUI slotCellPrefab;

    [Header("Optional Feedback Text")]
    [SerializeField] private TMP_Text statusText;

    [Header("Pause / Menu Lock (Optional)")]
    [SerializeField] private bool pauseGameWhileOpen = true;

    private int selectedSlotIndex = 0;
    private bool isOpen;
    private bool cellsBuilt;

    private void Awake()
    {
        if (panelRoot == null)
        {
            panelRoot = gameObject;
        }

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(() => SaveToSelectedOrSpecificSlot(selectedSlotIndex));
        }

        if (loadButton != null)
        {
            loadButton.onClick.AddListener(() => LoadFromSpecificSlot(selectedSlotIndex));
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseMenu);
        }

        BuildCellsIfNeeded();
        panelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (isOpen)
        {
            Debug.LogWarning($"[SaveLoadUI] OnDisable while isOpen=true | panelRootActive={(panelRoot != null && panelRoot.activeSelf)}\n{System.Environment.StackTrace}");
        }

        if (isOpen && pauseGameWhileOpen)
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
            for (int i = 0; i < targetCount; i++)
            {
                SaveSlotCellUI cell = Instantiate(slotCellPrefab, cellsContainer);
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
                    slotCells[i].Initialize(i, this);
                }
            }
        }

        cellsBuilt = true;
    }

    public void OpenMenu()
    {
        if (requireSafeZoneCheckFailed())
        {
            return;
        }

        BuildCellsIfNeeded();
        panelRoot.SetActive(true);
        isOpen = true;
        RefreshUIState();

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        Debug.Log($"[SaveLoadUI] OpenMenu | panelRoot={(panelRoot != null ? panelRoot.name : "NULL")} | activeSelf={(panelRoot != null && panelRoot.activeSelf)} | activeInHierarchy={(panelRoot != null && panelRoot.activeInHierarchy)} | timeScale={Time.timeScale}");
    }

    public void CloseMenu()
    {
        Debug.LogWarning($"[SaveLoadUI] CloseMenu called!\n{System.Environment.StackTrace}");
        panelRoot.SetActive(false);
        isOpen = false;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }
    }

    public void SelectSlot(int slotIndex)
    {
        int activeCount = Mathf.Min(Mathf.Max(1, slotCount), slotCells.Count);
        if (slotIndex < 0 || slotIndex >= activeCount) return;
        selectedSlotIndex = slotIndex;
        RefreshUIState();
    }

    private bool requireSafeZoneCheckFailed()
    {
        if (!SafeZone.IsPlayerSafe)
        {
            SetStatus("Must be in a safe zone to save.");
            return true;
        }
        return false;
    }

    public void RefreshUIState()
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

        if (loadButton != null)
        {
            loadButton.interactable = controller != null && controller.HasSaveSlot(selectedSlotIndex);
        }
    }

    public void SaveToSelectedOrSpecificSlot(int slotIndex)
    {
        if (requireSafeZoneCheckFailed())
            return;

        if (SaveController.Instance == null)
        {
            SetStatus("SaveController missing.");
            return;
        }

        selectedSlotIndex = slotIndex;
        SaveController.Instance.SaveToSlot(slotIndex);
        SetStatus($"Saved to DATA {slotIndex + 1:00}.");
        RefreshUIState();
    }

    public void LoadFromSpecificSlot(int slotIndex)
    {
        if (SaveController.Instance == null || !SaveController.Instance.HasSaveSlot(slotIndex))
        {
            SetStatus($"DATA {slotIndex + 1:00} is empty.");
            return;
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }

        isOpen = false;
        panelRoot.SetActive(false);
        SaveController.Instance.LoadFromSlot(slotIndex);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log("[SaveLoadUI] " + message);
    }
}