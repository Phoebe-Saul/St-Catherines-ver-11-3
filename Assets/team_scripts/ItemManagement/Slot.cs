using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Slot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
{
    [HideInInspector] public int slotIndex;
    [HideInInspector] public GameObject currentItem;

    [Header("Combine Highlight")]
    [Tooltip("assign the slot image or highlight overlay graphic. falls back to a graphic on this gameobject.")]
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
            Debug.LogWarning($"[Slot] no highlight graphic or highlight overlay object assigned on '{gameObject.name}'. combine will delay without visual highlight.");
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

        // handle second-slot combine click first
        if (InventoryController.Instance.TryHandleCombineSlotClick(slotIndex))
        {
            ItemActionPopup.Instance?.Hide();
            return;
        }

        // otherwise select slot and show the action popup if there's an item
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