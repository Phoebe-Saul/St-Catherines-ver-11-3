using UnityEngine;

public class InteractableSavePoint : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactRange = 2f;

    [Header("UI Reference")]
    [SerializeField] private GameObject savePromptUI;
    [SerializeField] private SaveLoadUI saveLoadUI;

    private Transform playerTransform;
    private SaveController saveController;

    void Start()
    {
        saveController = FindFirstObjectByType<SaveController>();
        if (saveController == null)
        {
            Debug.LogError("[InteractableSavePoint] SaveController not found in scene.");
        }

        if (saveLoadUI == null)
        {
            saveLoadUI = FindFirstObjectByType<SaveLoadUI>(FindObjectsInactive.Include);
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            Debug.Log("[InteractableSavePoint] Player next to shrine.");
        }
        else
        {
            Debug.LogError("[InteractableSavePoint] Player not found.");
        }

        if (savePromptUI != null)
        {
            savePromptUI.SetActive(false);
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        bool menuAlreadyOpen = MenuController.IsMenuOpen;
        bool canInteract = (distanceToPlayer <= interactRange && SafeZone.IsPlayerSafe && !menuAlreadyOpen);

        if (savePromptUI != null)
        {
            savePromptUI.SetActive(canInteract);
        }

        if (canInteract && Input.GetKeyDown(KeyCode.E))
        {
            OpenSaveMenu();
        }
    }

    void OpenSaveMenu()
    {
        Debug.Log($"[InteractableSavePoint] E pressed | saveLoadUI={(saveLoadUI != null ? saveLoadUI.name : "NULL")} | SafeZone={SafeZone.IsPlayerSafe} | MenuOpen={MenuController.IsMenuOpen}");

        if (saveLoadUI != null)
        {
            saveLoadUI.OpenMenu();
        }
        else
        {
            Debug.LogWarning("[InteractableSavePoint] saveLoadUI is null; assign it in the Inspector so it doesn't auto-save unexpectedly.");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}