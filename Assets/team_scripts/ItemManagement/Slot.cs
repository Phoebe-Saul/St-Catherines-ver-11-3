using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Slot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
{
    [HideInInspector] public int slotIndex;
    [HideInInspector] public GameObject currentItem;

    [Header("Combine Highlight")]
    [Tooltip("Assign the slot Image or highlight overlay Graphic. If left empty, falls back to a Graphic on this GameObject.")]
    [SerializeField] private Graphic highlightTarget;
    [SerializeField] private GameObject highlightOverlayObject;
    [SerializeField] private Color combineSelectedColor = new Color(1f, 0.85f, 0.2f, 1f);

    private Color normalColor = Color.white;
    private bool hasCachedNormalColor;
    private bool loggedMissingTarget;
    private Coroutine flashRoutine;

    private void Awake()
    {
        ResolveHighlightTarget();
        CacheNormalColor();

        if (highlightOverlayObject != null)
        {
            highlightOverlayObject.SetActive(false);
        }
    }

    private void ResolveHighlightTarget()
    {
        if (highlightTarget == null)
        {
            highlightTarget = GetComponent<Graphic>();
        }

        if (highlightTarget == null && highlightOverlayObject != null)
        {
            highlightTarget = highlightOverlayObject.GetComponent<Graphic>();
        }

        if (highlightTarget == null && highlightOverlayObject == null && !loggedMissingTarget)
        {
            loggedMissingTarget = true;
            Debug.LogWarning($"[Slot] No highlight Graphic or Highlight Overlay Object assigned on '{gameObject.name}'. Combine will delay without visual highlight.");
        }
    }

    private void CacheNormalColor()
    {
        ResolveHighlightTarget();

        if (highlightTarget != null && !hasCachedNormalColor)
        {
            normalColor = highlightTarget.color;
            hasCachedNormalColor = true;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (InventoryController.Instance == null) return;

        GameObject prefab = InventoryController.Instance.GetSlotItemPrefab(slotIndex);
        if (prefab != null && prefab.TryGetComponent(out ItemData data))
        {
            Debug.Log($"[Slot] index={slotIndex} prefab='{prefab.name}' itemDataID={data.GetInstanceID()}");
            InventoryUIManager.Instance?.DisplayHoverInfo(data);
        }
        else
        {
            InventoryUIManager.Instance?.ClearHoverInfo();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (InventoryController.Instance == null) return;

        // 1. If we're currently picking the second item to combine, handle that first
        if (InventoryController.Instance.TryHandleCombineSlotClick(slotIndex))
        {
            ItemActionPopup.Instance?.Hide();
            return;
        }

        // 2. Otherwise select this slot and open the action popup if an item is present
        InventoryController.Instance.SelectSlot(slotIndex);

        GameObject prefab = InventoryController.Instance.GetSlotItemPrefab(slotIndex);
        if (prefab != null && prefab.TryGetComponent(out ItemData data))
        {
            InventoryUIManager.Instance?.SelectAndAnimateItem(data);
            ItemActionPopup.Instance?.ShowForSlot(slotIndex, data, transform.position);
        }
        else
        {
            ItemActionPopup.Instance?.Hide();
        }
    }

    public void SetCombineHighlight(bool active)
    {
        CacheNormalColor();

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        ApplyHighlightVisual(active);
    }

    public void FlashCombineHighlight(float duration = 0.25f)
    {
        CacheNormalColor();

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine(duration));
    }

    private IEnumerator FlashRoutine(float duration)
    {
        ApplyHighlightVisual(true);
        yield return new WaitForSeconds(duration);
        ApplyHighlightVisual(false);
        flashRoutine = null;
    }

    private void ApplyHighlightVisual(bool active)
    {
        if (highlightOverlayObject != null)
        {
            highlightOverlayObject.SetActive(active);
        }

        if (highlightTarget != null)
        {
            highlightTarget.color = active ? combineSelectedColor : normalColor;
        }
    }
}