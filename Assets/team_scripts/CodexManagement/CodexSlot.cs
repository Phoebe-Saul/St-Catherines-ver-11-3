using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class CodexSlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Graphic backgroundGraphic;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private Transform visualParent;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(1f, 0.95f, 0.6f, 1f);
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.2f, 1f);

    public CodexEntryData EntryData { get; private set; }

    private CodexUIManager owner;
    private GameObject spawnedVisual;
    private bool isSelected;
    private bool isHovered;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshVisual();
    }

    public void Bind(CodexEntryData entry, CodexUIManager uiManager, GameObject visualPrefab)
    {
        ResolveReferences();
        EntryData = entry;
        owner = uiManager;

        if (titleLabel != null && entry != null)
        {
            titleLabel.text = entry.GetDisplayTitle();
        }

        if (spawnedVisual != null)
        {
            Destroy(spawnedVisual);
            spawnedVisual = null;
        }

        if (visualPrefab != null)
        {
            Transform parent = visualParent != null ? visualParent : transform;
            spawnedVisual = Instantiate(visualPrefab, parent);
            spawnedVisual.name = $"{entry.GetDisplayTitle()}_Visual";
        }

        RefreshVisual();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        RefreshVisual();

        if (isSelected && backgroundGraphic != null)
        {
            Debug.Log($"[CodexSlot] SetSelected(true) on {name} | graphic={backgroundGraphic.name} | color={backgroundGraphic.color}");
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (owner != null && EntryData != null)
        {
            owner.SelectEntry(EntryData, this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        RefreshVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        RefreshVisual();
    }

    private void ResolveReferences()
    {
        if (backgroundGraphic == null)
        {
            backgroundGraphic = GetComponent<Graphic>();
        }

        if (titleLabel == null)
        {
            titleLabel = GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void RefreshVisual()
    {
        if (backgroundGraphic == null)
        {
            return;
        }

        if (isSelected)
        {
            backgroundGraphic.color = selectedColor;
        }
        else if (isHovered)
        {
            backgroundGraphic.color = hoverColor;
        }
        else
        {
            backgroundGraphic.color = normalColor;
        }
    }

    
}