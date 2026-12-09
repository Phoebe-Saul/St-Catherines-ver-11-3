using UnityEngine;
using UnityEngine.InputSystem;

public class ComboDoorLock : MonoBehaviour
{
    public static ComboDoorLock ActiveDoorInRange;

    [Header("Combo Settings")]
    [SerializeField] private string doorId = "combo_door_01";
    [SerializeField] private int[] correctCode = new int[] { 4, 2, 7 };

    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool openUiOnInteractKey = true;
    [SerializeField] private NumberComboDialUI comboUI;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Sprite closedDoorSprite;
    [SerializeField] private Sprite openDoorSprite;
    [SerializeField] private GameObject doorClosedVisual;
    [SerializeField] private GameObject doorOpenVisual;

    [Header("Collision")]
    [SerializeField] private Collider2D doorCollider;
    [SerializeField] private bool disableAllChildColliders = true;

    private bool isUnlocked;

    public string DoorId => doorId;
    public bool IsUnlocked => isUnlocked;
    public int[] CorrectCode => correctCode;

    private void Awake()
    {
        if (doorRenderer == null)
        {
            doorRenderer = GetComponent<SpriteRenderer>();
        }

        ApplyDoorState();
    }

    private void Update()
    {
        if (isUnlocked || !openUiOnInteractKey || ActiveDoorInRange != this)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            OpenComboPuzzle();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isUnlocked && other.CompareTag(playerTag))
        {
            ActiveDoorInRange = this;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(playerTag) && ActiveDoorInRange == this)
        {
            ActiveDoorInRange = null;
        }
    }

    public void OpenComboPuzzle()
    {
        if (isUnlocked) return;

        if (comboUI != null)
        {
            comboUI.OpenForDoor(this);
        }
        else
        {
            Debug.LogWarning("[ComboDoorLock] Missing NumberComboDialUI reference.");
        }
    }

    public void UnlockDoor()
    {
        if (isUnlocked) return;

        isUnlocked = true;

        if (ActiveDoorInRange == this)
        {
            ActiveDoorInRange = null;
        }

        ApplyDoorState();
    }

    private void ApplyDoorState()
    {
        if (doorRenderer != null)
        {
            if (isUnlocked && openDoorSprite != null)
            {
                doorRenderer.sprite = openDoorSprite;
            }
            else if (!isUnlocked && closedDoorSprite != null)
            {
                doorRenderer.sprite = closedDoorSprite;
            }
        }

        if (doorClosedVisual != null)
        {
            doorClosedVisual.SetActive(!isUnlocked);
        }

        if (doorOpenVisual != null)
        {
            doorOpenVisual.SetActive(isUnlocked);
        }

        if (doorCollider != null)
        {
            doorCollider.enabled = !isUnlocked;
        }

        if (disableAllChildColliders)
        {
            Collider2D[] childColliders = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < childColliders.Length; i++)
            {
                if (!childColliders[i].isTrigger)
                {
                    childColliders[i].enabled = !isUnlocked;
                }
            }
        }
    }
}