using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CraftsmanGiftBox : MonoBehaviour
{
    [Header("Box State")]
    [SerializeField] private string boxId = "craftsman_gift_box_01";
    [SerializeField] private bool isOpened = false;

    [Header("Reward")]
    [SerializeField] private string rewardItemName = "Cottage Key";
    [SerializeField] private GameObject rewardWorldObject;

    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requireTriggerStay = true;

    [Header("Visuals & UI")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SlidingPuzzleUI puzzleUI;

    [Header("Popup UI")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text popupText;
    [SerializeField] private float popupDuration = 2.2f;
    [SerializeField] private float secondPopupDelay = 1.35f;

    private bool playerInRange;
    private Coroutine popupSequenceRoutine;
    private Coroutine hidePopupRoutine;

    public string BoxId => boxId;
    public bool IsOpened => isOpened;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (rewardWorldObject != null)
        {
            rewardWorldObject.SetActive(isOpened);
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }

        UpdateBoxVisual();
    }

    private void Update()
    {
        if (requireTriggerStay && !playerInRange)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Interact();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInRange = false;
        }
    }

    public void Interact()
    {
        if (isOpened)
        {
            ShowPopup("The box is already open.");
            return;
        }

        if (puzzleUI != null)
        {
            puzzleUI.OpenForBox(this);
        }
        else
        {
            Debug.LogWarning("[CraftsmanGiftBox] Missing SlidingPuzzleUI reference.");
        }
    }

    public void CompleteUnlock()
    {
        if (isOpened) return;

        isOpened = true;
        UpdateBoxVisual();

        if (rewardWorldObject != null)
        {
            rewardWorldObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[CraftsmanGiftBox] Reward World Object is not assigned.");
        }

        // TODO: Add the item to your player's inventory here
        // Example: InventoryManager.Instance.AddItemByName(rewardItemName, 1);

        if (popupSequenceRoutine != null)
        {
            StopCoroutine(popupSequenceRoutine);
        }
        popupSequenceRoutine = StartCoroutine(PlayUnlockPopupsRoutine());
    }

    private IEnumerator PlayUnlockPopupsRoutine()
    {
        ShowPopup("The box opened!");

        if (secondPopupDelay > 0f)
        {
            yield return new WaitForSeconds(secondPopupDelay);
        }

        ShowPopup($"You got {rewardItemName}");
        popupSequenceRoutine = null;
    }

    private void ShowPopup(string message)
    {
        Debug.Log($"[Popup] {message}");

        if (popupText != null)
        {
            popupText.text = message;
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(true);
        }

        if (hidePopupRoutine != null)
        {
            StopCoroutine(hidePopupRoutine);
        }

        if (popupDuration > 0f)
        {
            hidePopupRoutine = StartCoroutine(HidePopupAfterDelay());
        }
    }

    private IEnumerator HidePopupAfterDelay()
    {
        yield return new WaitForSeconds(popupDuration);
        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
        hidePopupRoutine = null;
    }

    private void UpdateBoxVisual()
    {
        if (spriteRenderer == null) return;

        if (isOpened && openSprite != null)
        {
            spriteRenderer.sprite = openSprite;
        }
        else if (!isOpened && closedSprite != null)
        {
            spriteRenderer.sprite = closedSprite;
        }
    }
}