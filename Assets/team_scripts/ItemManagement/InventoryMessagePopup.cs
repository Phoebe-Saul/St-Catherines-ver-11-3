using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryMessagePopup : MonoBehaviour
{
    public static InventoryMessagePopup Instance;

    [Header("UI References")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button closeButton;
    [SerializeField] private float autoHideSeconds = 2f;

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (closeButton != null)
            closeButton.onClick.AddListener(Hide);

        Hide();
    }

    public void Show(string message)
    {
        if (popupRoot == null) return;

        if (messageText != null)
            messageText.text = message;

        popupRoot.SetActive(true);
        popupRoot.transform.SetAsLastSibling();

        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        if (autoHideSeconds > 0f)
            hideRoutine = StartCoroutine(AutoHideAfterDelay());
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private IEnumerator AutoHideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(autoHideSeconds);
        Hide();
    }
}