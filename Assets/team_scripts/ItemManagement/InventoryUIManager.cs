using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryUIManager : MonoBehaviour
{
    public static InventoryUIManager Instance;

    [Header("UI References")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Preview Window Reference")]
    [SerializeField] private GameObject previewObject;
    [SerializeField] private Image previewImage;
    [SerializeField] private bool clearPreviewOnExit = false;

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
        ClearHoverInfo();
        ClearPreview();
    }

    public void DisplayHoverInfo(ItemData itemData)
    {
        if (itemData == null)
        {
            ClearHoverInfo();
            return;
        }

        if (nameText != null)
        {
            nameText.text = itemData.itemName;
        }

        if (descriptionText != null)
        {
            descriptionText.text = itemData.itemDescription;
        }

        ApplyPreview(itemData);
    }

    public void ClearHoverInfo()
    {
        if (nameText != null)
        {
            nameText.text = "";
        }

        if (descriptionText != null)
        {
            descriptionText.text = "Hover over an item to inspect.";
        }

        if (clearPreviewOnExit)
        {
            ClearPreview();
        }
    }

    public void SelectAndAnimateItem(ItemData itemData)
    {
        ApplyPreview(itemData);
    }

    public void ApplyPreview(ItemData itemData)
    {
        if (itemData == null || itemData.previewSprite == null)
        {
            ClearPreview();
            return;
        }

        if (previewImage != null)
        {
            previewImage.sprite = itemData.previewSprite;
            previewImage.enabled = true;
            previewImage.gameObject.SetActive(true);
        }

        if (previewObject != null)
        {
            previewObject.SetActive(true);
        }
    }

    public void ClearPreview()
    {
        if (previewImage != null)
        {
            previewImage.sprite = null;
            previewImage.gameObject.SetActive(false);
        }

        if (previewObject != null)
        {
            previewObject.SetActive(false);
        }
    }
}