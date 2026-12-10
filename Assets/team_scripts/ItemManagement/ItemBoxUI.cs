using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ItemBoxUI : MonoBehaviour
{
    private enum SelectionSource
    {
        None,
        Chest,
        Inventory
    }

    [Header("Left Side - Scrollable Chest List")]
    [SerializeField] private Transform chestGridContent;
    [SerializeField] private GameObject chestSlotPrefab;
    [SerializeField] private GameObject slotPrefab;

    [Header("Right Side - 4x3 Inventory Grid")]
    [SerializeField] private Transform inventoryGridContent;
    [SerializeField] private GameObject inventorySlotPrefab;

    [Header("Description Window References")]
    [SerializeField] private GameObject descriptionPanel;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text itemDescriptionText;
    [SerializeField] private TMP_Text itemQuantityText;

    [Header("Transfer Controls")]
    [SerializeField] private Button transferButton;
    [SerializeField] private TMP_Text transferButtonLabel;

    private readonly List<GameObject> _spawnedChestSlots = new List<GameObject>();
    private readonly List<GameObject> _spawnedInventorySlots = new List<GameObject>();

    private SelectionSource _selectedSource = SelectionSource.None;
    private int _selectedIndex = -1;
    private ItemBoxStorage _subscribedStorage;

    private void OnEnable()
    {
        EnsureStorageSubscription();

        if (transferButton != null)
        {
            transferButton.onClick.RemoveListener(TransferSelectedItem);
            transferButton.onClick.AddListener(TransferSelectedItem);
        }

        ClearSelectionAndDescription();
        RefreshAllUI();
    }

    private void Start()
    {
        EnsureStorageSubscription();
        RefreshAllUI();
    }

    private void OnDisable()
    {
        UnsubscribeStorage();

        if (transferButton != null)
        {
            transferButton.onClick.RemoveListener(TransferSelectedItem);
        }

        ClearSelectionAndDescription();
    }

    private void EnsureStorageSubscription()
    {
        ItemBoxStorage current = ItemBoxStorage.Instance;
        if (current == _subscribedStorage) return;

        UnsubscribeStorage();

        if (current != null)
        {
            _subscribedStorage = current;
            _subscribedStorage.OnStorageChanged += RefreshAllUI;
        }
    }

    private void UnsubscribeStorage()
    {
        if (_subscribedStorage != null)
        {
            _subscribedStorage.OnStorageChanged -= RefreshAllUI;
            _subscribedStorage = null;
        }
    }

    public void RefreshAllUI()
    {
        if (this == null || !isActiveAndEnabled) return;

        EnsureStorageSubscription();
        RefreshChestUI();
        RefreshInventoryUI();
        UpdateTransferButtonState();
    }

    public void RefreshChestUI()
    {
        foreach (GameObject obj in _spawnedChestSlots)
        {
            if (obj != null) Destroy(obj);
        }
        _spawnedChestSlots.Clear();

        GameObject prefabToUse = chestSlotPrefab != null ? chestSlotPrefab : slotPrefab;
        if (ItemBoxStorage.Instance == null || chestGridContent == null || prefabToUse == null) return;

        for (int c = chestGridContent.childCount - 1; c >= 0; c--)
        {
            Transform child = chestGridContent.GetChild(c);
            if (child != null) Destroy(child.gameObject);
        }

        var items = ItemBoxStorage.Instance.storedItems;
        if (items == null) return;

        for (int i = 0; i < items.Count; i++)
        {
            int slotIndex = i;
            StoredSlot stored = items[slotIndex];
            if (stored == null || stored.item == null || stored.quantity <= 0) continue;

            GameObject slotObj = Instantiate(prefabToUse, chestGridContent);
            _spawnedChestSlots.Add(slotObj);

            EnsureSlotClickable(slotObj, () => SelectChestSlot(slotIndex));

            // spawn uiPrefab instead of worldPrefab so we don't get white squares or world object weirdness
            GameObject prefabToSpawn = stored.uiPrefab != null ? stored.uiPrefab : stored.item.gameObject;
            SpawnItemInsideSlot(slotObj, prefabToSpawn, stored.item, stored.quantity, stored.item.isStackable);
        }

        Canvas.ForceUpdateCanvases();
        if (chestGridContent is RectTransform chestRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(chestRect);
        }
    }

    public void RefreshInventoryUI()
    {
        foreach (GameObject obj in _spawnedInventorySlots)
        {
            if (obj != null) Destroy(obj);
        }
        _spawnedInventorySlots.Clear();

        GameObject prefabToUse = inventorySlotPrefab != null ? inventorySlotPrefab : slotPrefab;
        if (InventoryController.Instance == null || inventoryGridContent == null || prefabToUse == null) return;

        for (int c = inventoryGridContent.childCount - 1; c >= 0; c--)
        {
            Transform child = inventoryGridContent.childCount > 0 ? inventoryGridContent.GetChild(c) : null;
            if (child != null) Destroy(child.gameObject);
        }

        int count = InventoryController.Instance.SlotCount;

        for (int i = 0; i < count; i++)
        {
            int invIndex = i;
            GameObject itemPrefab = InventoryController.Instance.GetSlotItemPrefab(invIndex);
            int quantity = InventoryController.Instance.GetSlotQuantity(invIndex);

            Debug.Log($"[ItemBoxUI] inv slot {invIndex}: prefab={(itemPrefab != null ? itemPrefab.name : "NULL")}, qty={quantity}");

            GameObject slotObj = Instantiate(prefabToUse, inventoryGridContent);
            _spawnedInventorySlots.Add(slotObj);

            EnsureSlotClickable(slotObj, () => SelectInventorySlot(invIndex));

            if (itemPrefab != null && quantity > 0)
            {
                ItemData data = itemPrefab.GetComponent<ItemData>();
                bool isStackable = data != null && data.isStackable;
                SpawnItemInsideSlot(slotObj, itemPrefab, data, quantity, isStackable);
            }
        }

        if (inventoryGridContent is RectTransform invRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(invRect);
        }
    }

    private void EnsureSlotClickable(GameObject slotObj, System.Action onClickAction)
    {
        if (slotObj == null) return;

        Graphic rootGraphic = slotObj.GetComponent<Graphic>();
        if (rootGraphic == null)
        {
            Image img = slotObj.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.01f);
            img.raycastTarget = true;
        }
        else
        {
            rootGraphic.raycastTarget = true;
        }

        SlotClickRelay relay = slotObj.GetComponent<SlotClickRelay>();
        if (relay == null)
        {
            relay = slotObj.AddComponent<SlotClickRelay>();
        }
        relay.Initialize(onClickAction);
    }

    private void SpawnItemInsideSlot(GameObject slotObj, GameObject itemPrefab, ItemData data, int quantity, bool isStackable)
    {
        if (slotObj == null || itemPrefab == null) return;

        GameObject spawnedItem = Instantiate(itemPrefab, slotObj.transform);
        spawnedItem.SetActive(true);

        if (spawnedItem.TryGetComponent(out RectTransform rect))
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            if (rect.sizeDelta.x <= 0f || rect.sizeDelta.y <= 0f)
            {
                rect.sizeDelta = new Vector2(80f, 80f);
            }
        }

        if (spawnedItem.TryGetComponent(out Button itemBtn))
        {
            itemBtn.enabled = false;
        }

        // fall back to previewSprite if an image has no sprite set
        Sprite spriteToUse = data != null ? data.previewSprite : null;
        foreach (Graphic g in spawnedItem.GetComponentsInChildren<Graphic>(true))
        {
            g.raycastTarget = false;
            g.enabled = true;

            if (g is Image img && spriteToUse != null && img.sprite == null)
            {
                img.sprite = spriteToUse;
            }
        }

        CanvasGroup cg = spawnedItem.GetComponentInChildren<CanvasGroup>(true);
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = false;
        }

        TMP_Text qtyText = spawnedItem.GetComponentInChildren<TMP_Text>(true);
        if (qtyText != null)
        {
            bool showCount = isStackable && quantity > 1;
            qtyText.text = showCount ? quantity.ToString() : "";
            qtyText.gameObject.SetActive(showCount);
        }

        spawnedItem.transform.SetAsLastSibling();
    }

    private void SelectChestSlot(int chestIndex)
    {
        if (ItemBoxStorage.Instance == null || ItemBoxStorage.Instance.storedItems == null) return;
        if (chestIndex < 0 || chestIndex >= ItemBoxStorage.Instance.storedItems.Count) return;

        StoredSlot stored = ItemBoxStorage.Instance.storedItems[chestIndex];
        if (stored == null || stored.item == null) return;

        _selectedSource = SelectionSource.Chest;
        _selectedIndex = chestIndex;

        ShowDescription(stored.item, stored.quantity, "Chest");
        UpdateTransferButtonState();
    }

    private void SelectInventorySlot(int invIndex)
    {
        if (InventoryController.Instance == null) return;

        GameObject itemPrefab = InventoryController.Instance.GetSlotItemPrefab(invIndex);
        int quantity = InventoryController.Instance.GetSlotQuantity(invIndex);
        if (itemPrefab == null || quantity <= 0) return;

        if (!itemPrefab.TryGetComponent(out ItemData itemData)) return;

        _selectedSource = SelectionSource.Inventory;
        _selectedIndex = invIndex;

        ShowDescription(itemData, quantity, "Inventory");
        UpdateTransferButtonState();
    }

    private void ShowDescription(ItemData data, int quantity, string sourceLabel)
    {
        if (data == null) return;

        if (descriptionPanel != null)
        {
            descriptionPanel.SetActive(true);
        }

        if (itemNameText != null)
        {
            itemNameText.text = string.IsNullOrWhiteSpace(data.itemName) ? data.name : data.itemName;
        }

        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = string.IsNullOrWhiteSpace(data.itemDescription)
                ? "No description available."
                : data.itemDescription;
        }

        if (itemQuantityText != null)
        {
            itemQuantityText.text = $"{sourceLabel}: {quantity}";
        }
    }

    private void ClearSelectionAndDescription()
    {
        _selectedSource = SelectionSource.None;
        _selectedIndex = -1;

        if (itemNameText != null) itemNameText.text = "";
        if (itemDescriptionText != null) itemDescriptionText.text = "";
        if (itemQuantityText != null) itemQuantityText.text = "";

        if (descriptionPanel != null)
        {
            descriptionPanel.SetActive(false);
        }

        UpdateTransferButtonState();
    }

    private void UpdateTransferButtonState()
    {
        bool hasSelection = _selectedSource != SelectionSource.None && _selectedIndex >= 0;

        if (transferButton != null)
        {
            transferButton.interactable = hasSelection;
        }

        if (transferButtonLabel != null)
        {
            if (_selectedSource == SelectionSource.Inventory)
                transferButtonLabel.text = "Store in Box";
            else if (_selectedSource == SelectionSource.Chest)
                transferButtonLabel.text = "Take Item";
            else
                transferButtonLabel.text = "Transfer";
        }
    }

    public void TransferSelectedItem()
    {
        if (_selectedSource == SelectionSource.Inventory)
        {
            TransferFromInventoryToChest(_selectedIndex);
        }
        else if (_selectedSource == SelectionSource.Chest)
        {
            TransferFromChestToInventory(_selectedIndex);
        }
    }

    private void TransferFromInventoryToChest(int invIndex)
    {
        if (ItemBoxStorage.Instance == null || InventoryController.Instance == null) return;

        GameObject itemPrefab = InventoryController.Instance.GetSlotItemPrefab(invIndex);
        int quantity = InventoryController.Instance.GetSlotQuantity(invIndex);
        if (itemPrefab == null || quantity <= 0) return;

        if (!itemPrefab.TryGetComponent(out ItemData itemData)) return;

        if (ItemBoxStorage.Instance.DepositItem(itemData, quantity, itemPrefab))
        {
            InventoryController.Instance.RemoveFromSlot(invIndex, quantity);
            ClearSelectionAndDescription();
            RefreshAllUI();
        }
        else
        {
            Debug.Log("storage box is full!");
        }
    }

    private void TransferFromChestToInventory(int chestIndex)
    {
        if (ItemBoxStorage.Instance == null || InventoryController.Instance == null || ItemBoxStorage.Instance.storedItems == null) return;
        if (chestIndex < 0 || chestIndex >= ItemBoxStorage.Instance.storedItems.Count) return;

        StoredSlot target = ItemBoxStorage.Instance.storedItems[chestIndex];
        if (target == null) return;

        GameObject prefabToAdd = target.uiPrefab != null ? target.uiPrefab : target.item?.gameObject;
        if (prefabToAdd == null) return;

        if (InventoryController.Instance.AddItem(prefabToAdd, target.quantity))
        {
            ItemBoxStorage.Instance.WithdrawItem(chestIndex, out _);
            ClearSelectionAndDescription();
            RefreshAllUI();
        }
        else
        {
            Debug.Log("inventory is full — cannot withdraw item.");
        }
    }

    private class SlotClickRelay : MonoBehaviour, IPointerClickHandler
    {
        private System.Action _onClick;

        public void Initialize(System.Action onClick)
        {
            _onClick = onClick;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _onClick?.Invoke();
        }
    }
}