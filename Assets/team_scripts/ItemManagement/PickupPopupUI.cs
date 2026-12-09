using System.Collections;
using UnityEngine;
using TMPro;

public class PickupPopupUI : MonoBehaviour
{
    public static PickupPopupUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text popupText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Timing")]
    [SerializeField] private float displayDuration = 1.6f;
    [SerializeField] private float fadeDuration = 0.35f;

    private Coroutine activeRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (popupRoot == null)
        {
            popupRoot = gameObject;
        }

        if (canvasGroup == null && popupRoot != null)
        {
            canvasGroup = popupRoot.GetComponent<CanvasGroup>();
        }

        HideImmediate();
    }

    public void ShowPickup(ItemData itemData, int quantity = 1)
    {
        if (itemData == null) return;
        ShowMessage(itemData.GetPickupMessage(quantity));
    }

    public void ShowMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        if (popupText != null)
        {
            popupText.text = message;
        }

        if (popupRoot != null && !popupRoot.activeSelf)
        {
            popupRoot.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        activeRoutine = StartCoroutine(AutoHideRoutine());
    }

    private IEnumerator AutoHideRoutine()
    {
        yield return new WaitForSecondsRealtime(displayDuration);

        if (canvasGroup != null && fadeDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(1f - (elapsed / fadeDuration));
                yield return null;
            }
        }

        HideImmediate();
        activeRoutine = null;
    }

    private void HideImmediate()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }
}