using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ItemBoxInteractable : MonoBehaviour
{
    [SerializeField] private GameObject itemBoxUIPanel;
    [SerializeField] private string panelObjectName = "ItemBoxPanel";
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private bool _playerInRange;

    private void Awake()
    {
        EnsurePanelReference();
    }

    private void Update()
    {
        if (_playerInRange && Input.GetKeyDown(interactKey))
        {
            ToggleBoxUI();
        }
    }

    private void ToggleBoxUI()
    {
        if (!EnsurePanelReference())
        {
            Debug.LogWarning($"[ItemBoxInteractable] itemBoxUIPanel is null/destroyed on '{name}'. Assign it in the Inspector.", this);
            return;
        }

        bool isOpening = !itemBoxUIPanel.activeSelf;
        itemBoxUIPanel.SetActive(isOpening);

        // Optional: Pause player movement while digging through the box
        // PlayerController.Instance.SetCanMove(!isOpening);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = false;
            if (itemBoxUIPanel != null)
            {
                itemBoxUIPanel.SetActive(false);
            }
        }
    }

    private bool EnsurePanelReference()
    {
        if (itemBoxUIPanel != null) return true;

        if (string.IsNullOrEmpty(panelObjectName)) return false;

        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject candidate = allObjects[i];
            if (candidate == null) continue;
            if (candidate.name != panelObjectName) continue;
            if (!candidate.scene.IsValid()) continue;

            itemBoxUIPanel = candidate;
            return true;
        }

        return false;
    }
}