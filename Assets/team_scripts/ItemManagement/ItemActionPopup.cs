using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemActionPopup : MonoBehaviour
{
    public static ItemActionPopup Instance;

    [Header("UI References")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button useButton;
    [SerializeField] private Button combineButton;
    [SerializeField] private TMP_Text combineLabel;
    [SerializeField] private Button dropButton;
    [SerializeField] private Vector3 screenOffset = new Vector3(60f, 0f, 0f);

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (useButton != null)
            useButton.onClick.AddListener(OnUseClicked);

        if (combineButton != null)
            combineButton.onClick.AddListener(OnCombineClicked);

        if (dropButton != null)
            dropButton.onClick.AddListener(OnDropClicked);

        Hide();
    }

    public void ShowForSlot(int slotIndex, ItemData data, Vector3 anchorWorldPos)
    {
        if (popupRoot == null || data == null) return;

        popupRoot.SetActive(true);
        popupRoot.transform.SetAsLastSibling();
        popupRoot.transform.position = anchorWorldPos + screenOffset;

        if (useButton != null)
            useButton.gameObject.SetActive(true);

        if (combineButton != null)
        {
            combineButton.gameObject.SetActive(true);
            if (combineLabel != null)
            {
                combineLabel.text = "Combine";
            }
        }
    }

    public void Hide()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void OnUseClicked()
    {
        if (InventoryController.Instance == null) return;

        InventoryController.Instance.UseSelectedItem();
        Hide();
    }

    private void OnCombineClicked()
    {
        if (InventoryController.Instance == null) return;

        InventoryController.Instance.StartCombineWithSelectedSlot();
        Hide();
    }

    private void OnDropClicked()
    {
        if (InventoryController.Instance == null) return;

        InventoryController.Instance.DropSelectedItem();
        Hide();
    }
}