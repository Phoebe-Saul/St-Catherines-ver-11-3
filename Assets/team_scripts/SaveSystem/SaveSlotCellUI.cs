using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SaveSlotCellUI : MonoBehaviour
{
    [Header("Cell Labels")]
    [SerializeField] private TMP_Text slotNumberText;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text timestampText;
    [SerializeField] private TMP_Text statusDetailText;

    [Header("Cell Selection & Actions")]
    [SerializeField] private Button selectCellButton;
    [SerializeField] private Button saveHereButton;
    [SerializeField] private Button loadHereButton;
    [SerializeField] private GameObject selectedFrame;

    private int slotIndex;
    private SaveLoadUI ownerUI;
    private LoadGameUI loadOwnerUI;

    public void Initialize(int index, SaveLoadUI owner)
    {
        slotIndex = index;
        ownerUI = owner;
        loadOwnerUI = null;

        if (saveHereButton != null)
        {
            saveHereButton.gameObject.SetActive(true);
        }

        if (selectCellButton != null)
        {
            selectCellButton.onClick.RemoveAllListeners();
            selectCellButton.onClick.AddListener(() => ownerUI.SelectSlot(slotIndex));
        }

        if (saveHereButton != null)
        {
            saveHereButton.onClick.RemoveAllListeners();
            saveHereButton.onClick.AddListener(() => ownerUI.SaveToSelectedOrSpecificSlot(slotIndex));
        }

        if (loadHereButton != null)
        {
            loadHereButton.onClick.RemoveAllListeners();
            loadHereButton.onClick.AddListener(() => ownerUI.LoadFromSpecificSlot(slotIndex));
        }
    }

    public void InitializeForLoadOnly(int index, LoadGameUI owner)
    {
        slotIndex = index;
        loadOwnerUI = owner;
        ownerUI = null;

        if (selectCellButton != null)
        {
            selectCellButton.onClick.RemoveAllListeners();
            selectCellButton.onClick.AddListener(() => loadOwnerUI.SelectSlot(slotIndex));
        }

        if (saveHereButton != null)
        {
            saveHereButton.onClick.RemoveAllListeners();
            saveHereButton.gameObject.SetActive(false);
        }

        if (loadHereButton != null)
        {
            loadHereButton.onClick.RemoveAllListeners();
            loadHereButton.onClick.AddListener(() => loadOwnerUI.LoadFromSlot(slotIndex));
        }
    }

    public void Refresh(SaveData data, bool isSelected)
    {
        if (slotNumberText != null)
        {
            slotNumberText.text = $"DATA {slotIndex + 1:00}";
        }

        if (selectedFrame != null)
        {
            selectedFrame.SetActive(isSelected);
        }

        bool hasData = data != null;

        if (locationText != null)
        {
            if (!hasData)
            {
                locationText.text = "New Data";
            }
            else if (SaveController.Instance != null)
            {
                locationText.text = SaveController.Instance.GetDisplayLocationName(data.sceneName);
            }
            else
            {
                locationText.text = string.IsNullOrWhiteSpace(data.sceneName) ? "Unknown Area" : data.sceneName;
            }
        }

        if (timestampText != null)
        {
            timestampText.text = hasData ? (data.savedTimestamp ?? "") : "";
        }

        if (statusDetailText != null)
        {
            statusDetailText.text = hasData ? $"HP {data.currentHealth}/{data.maxHealth}" : "New Data";
        }

        if (loadHereButton != null)
        {
            loadHereButton.interactable = hasData;
        }
    }
}