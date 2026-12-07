using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CraftsmanGiftBox : MonoBehaviour
{
    [Header("Box State")]
    [SerializeField] private string boxId = "craftsman_gift_box_01";
    [SerializeField] private bool isOpened = false;

    [Header("Reward")]
    [SerializeField] private string rewardItemName = "Cottage Key";

    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requireTriggerStay = true;

    [Header("Visuals & UI")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SlidingPuzzleUI puzzleUI;

    [Header("Pop-Up Timing")]
    [SerializeField] private float secondPopupDelay = 1.35f;

    private bool playerInRange;

    public string BoxId => boxId;
    public bool IsOpened => isOpened;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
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

        // TODO: Add the item to your player's inventory here
        // Example: InventoryManager.Instance.AddItemByName(rewardItemName, 1);

        StartCoroutine(PlayUnlockPopupsRoutine());
    }

    private IEnumerator PlayUnlockPopupsRoutine()
    {
        ShowPopup("The box opened!");

        if (secondPopupDelay > 0f)
        {
            yield return new WaitForSeconds(secondPopupDelay);
        }

        ShowPopup($"You got {rewardItemName}");
    }

    private void ShowPopup(string message)
    {
        // TODO: Call your existing pop-up / notification UI method here
        Debug.Log($"[Popup] {message}");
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