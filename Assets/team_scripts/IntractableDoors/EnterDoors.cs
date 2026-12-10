using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EnterDoors : MonoBehaviour
{
    public static EnterDoors ActiveDoorInRange { get; private set; }

    // static so unlocked state and message flags survive scene loads
    private static readonly HashSet<string> UnlockedDoors = new HashSet<string>();
    private static readonly HashSet<string> UnlockedMessageShownDoors = new HashSet<string>();

    [Header("Door & Target")]
    [SerializeField] private string doorId;
    [SerializeField] private string targetSceneName;
    [SerializeField] private string targetSpawnId;
    [SerializeField] private bool requireInteractKey = true;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Lock & Key")]
    [SerializeField] private bool isLocked = false;
    [SerializeField] private string requiredKeyId;
    [SerializeField] private bool consumeKeyOnUnlock = false;
    [SerializeField] private bool stayUnlockedOnceOpened = true;

    [Header("In-Scene Message Objects")]
    [SerializeField] private GameObject lockedMessageObject;
    [SerializeField] private string lockedMessage = "It's locked.";

    [SerializeField] private GameObject unlockedMessageObject;
    [SerializeField] private string unlockedMessage = "Unlocked!";
    [SerializeField] private bool showUnlockedMessageOnlyOnce = true;

    [SerializeField] private float messageDuration = 2f;

    [Header("Return Position")]
    [SerializeField] private bool saveReturnPosition = true;

    private bool playerInRange;
    private bool hasUnlockedOnce;
    private bool isLoadingScene;
    private Coroutine hideLockedRoutine;
    private Coroutine hideUnlockedRoutine;

    public bool IsEffectivelyLocked
    {
        get
        {
            if (stayUnlockedOnceOpened && (hasUnlockedOnce || UnlockedDoors.Contains(DoorKey)))
            {
                return false;
            }

            return isLocked;
        }
    }

    public string RequiredKeyId => requiredKeyId;
    public bool ConsumeKeyOnUnlock => consumeKeyOnUnlock;

    private string DoorKey => string.IsNullOrWhiteSpace(doorId)
        ? $"{gameObject.scene.name}_{gameObject.name}"
        : doorId.Trim();

    private void Awake()
    {
        if (lockedMessageObject != null) lockedMessageObject.SetActive(false);
        if (unlockedMessageObject != null) unlockedMessageObject.SetActive(false);

        if (stayUnlockedOnceOpened && UnlockedDoors.Contains(DoorKey))
        {
            hasUnlockedOnce = true;
            isLocked = false;
        }
    }

    private void OnDisable()
    {
        if (ActiveDoorInRange == this)
        {
            ActiveDoorInRange = null;
        }
    }

    private void Update()
    {
        if (isLoadingScene) return;

        if (requireInteractKey && playerInRange && Input.GetKeyDown(interactKey))
        {
            TryEnterDoor();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        ActiveDoorInRange = this;

        if (!requireInteractKey && !isLoadingScene)
        {
            TryEnterDoor();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        if (ActiveDoorInRange == this)
        {
            ActiveDoorInRange = null;
        }
    }

    private void TryEnterDoor()
    {
        if (IsEffectivelyLocked)
        {
            string msg = string.IsNullOrWhiteSpace(lockedMessage) ? "It's locked." : lockedMessage;
            ShowMessageObject(lockedMessageObject, msg, ref hideLockedRoutine, () => hideLockedRoutine = null);
            return;
        }

        LoadTargetScene();
    }

    // called from inventory "use" button; doesn't auto-load the next scene
    public bool TryUnlockWithKey(string providedKeyId)
    {
        if (!IsEffectivelyLocked || string.IsNullOrWhiteSpace(requiredKeyId))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(providedKeyId) ||
            !string.Equals(requiredKeyId.Trim(), providedKeyId.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        hasUnlockedOnce = true;
        isLocked = false;

        if (stayUnlockedOnceOpened)
        {
            UnlockedDoors.Add(DoorKey);
        }

        bool alreadyShown = UnlockedMessageShownDoors.Contains(DoorKey);
        bool shouldShowUnlocked = !string.IsNullOrWhiteSpace(unlockedMessage)
            && (!showUnlockedMessageOnlyOnce || !alreadyShown);

        if (shouldShowUnlocked)
        {
            UnlockedMessageShownDoors.Add(DoorKey);
            ShowMessageObject(unlockedMessageObject, unlockedMessage, ref hideUnlockedRoutine, () => hideUnlockedRoutine = null);
        }

        return true;
    }

    private void ShowMessageObject(GameObject messageObj, string message, ref Coroutine activeRoutine, Action clearRoutine)
    {
        if (messageObj == null)
        {
            Debug.LogWarning($"[Door '{doorId}'] message object not assigned on '{gameObject.name}': {message}");
            return;
        }

        SetTextOnObject(messageObj, message);
        messageObj.SetActive(true);

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        activeRoutine = StartCoroutine(HideAfterDelay(messageObj, messageDuration, clearRoutine));
    }

    private void SetTextOnObject(GameObject messageObj, string message)
    {
        TMP_Text tmpText = messageObj.GetComponent<TMP_Text>();
        if (tmpText != null)
        {
            tmpText.text = message;
            return;
        }

        tmpText = messageObj.GetComponentInChildren<TMP_Text>(true);
        if (tmpText != null)
        {
            tmpText.text = message;
            return;
        }

        Text legacyText = messageObj.GetComponent<Text>();
        if (legacyText != null)
        {
            legacyText.text = message;
            return;
        }

        legacyText = messageObj.GetComponentInChildren<Text>(true);
        if (legacyText != null)
        {
            legacyText.text = message;
        }
    }

    private IEnumerator HideAfterDelay(GameObject messageObj, float delay, Action onComplete)
    {
        yield return new WaitForSeconds(delay);
        if (messageObj != null)
        {
            messageObj.SetActive(false);
        }
        onComplete?.Invoke();
    }

    private void LoadTargetScene()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning("target scene name is empty on " + gameObject.name);
            return;
        }

        isLoadingScene = true;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (saveReturnPosition && player != null)
        {
            DoorSpawnContext.ReturnPosition = player.transform.position;
            DoorSpawnContext.ReturnSceneName = SceneManager.GetActiveScene().name;
            DoorSpawnContext.HasReturnPosition = true;
        }

        DoorSpawnContext.NextSpawnId = targetSpawnId;
        SceneManager.LoadScene(targetSceneName);
    }
}