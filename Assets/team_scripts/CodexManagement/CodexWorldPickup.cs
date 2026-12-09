using System.Text;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CodexWorldPickup : MonoBehaviour
{
    [Header("Codex Entry")]
    [Tooltip("Drag the codex entry prefab (with CodexEntryData attached)")]
    [SerializeField] private CodexEntryData entryPrefabOrData;
    [SerializeField] private bool pickupOnTouch = false;
    [SerializeField] private bool destroyWorldObjectOnCollect = true;

    [Header("Persistence")]
    [SerializeField] private string pickupId;

    private bool playerInRange;
    private float spawnTime;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        EnsurePickupId();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying && string.IsNullOrWhiteSpace(pickupId))
        {
            EnsurePickupId();
        }
    }

    [ContextMenu("Regenerate Pickup ID")]
    private void EnsurePickupId()
    {
        string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
            ? gameObject.scene.name
            : "NoScene";

        string hierarchyPath = GetHierarchyPath(transform);
        pickupId = $"{sceneName}:{hierarchyPath}";
    }

    private static string GetHierarchyPath(Transform current)
    {
        StringBuilder sb = new StringBuilder(current.name);
        while (current.parent != null)
        {
            current = current.parent;
            sb.Insert(0, current.name + "/");
        }
        return sb.ToString();
    }

    private void Awake()
    {
        spawnTime = Time.time;
    }

    private void Start()
    {
        if (string.IsNullOrWhiteSpace(pickupId))
        {
            EnsurePickupId();
        }

        if (CodexManager.Instance != null && CodexManager.Instance.IsPickupCollected(pickupId))
        {
            gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!pickupOnTouch && playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            CollectAndRead();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (pickupOnTouch && Time.time - spawnTime > 0.25f)
        {
            CollectAndRead();
        }
        else
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }

    public void CollectAndRead()
    {
        if (entryPrefabOrData == null)
        {
            Debug.LogWarning($"CodexWorldPickup on {gameObject.name} is missing entryPrefabOrData!");
            return;
        }

        if (CodexManager.Instance == null)
        {
            Debug.LogWarning("CodexManager.Instance is missing in the scene!");
            return;
        }

        CodexManager.Instance.UnlockEntry(entryPrefabOrData, openViewer: true);

        if (PickupPopupUI.Instance != null)
        {
            PickupPopupUI.Instance.ShowMessage(entryPrefabOrData.GetPopupMessage());
        }

        if (!string.IsNullOrWhiteSpace(pickupId))
        {
            CodexManager.Instance.MarkPickupCollected(pickupId);
        }

        if (destroyWorldObjectOnCollect)
        {
            Destroy(gameObject);
        }
    }
}