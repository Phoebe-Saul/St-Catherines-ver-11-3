using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CodexWorldPickup : MonoBehaviour
{
    [Header("Codex Entry")]
    [Tooltip("Drag the codex entry prefab (with CodexEntryData attached)")]
    [SerializeField] private CodexEntryData entryPrefabOrData;
    [SerializeField] private bool pickupOnTouch = false;
    [SerializeField] private bool destroyWorldObjectOnCollect = true;

    private bool playerInRange;
    private float spawnTime;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        spawnTime = Time.time;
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

        if (destroyWorldObjectOnCollect)
        {
            Destroy(gameObject);
        }
    }
}