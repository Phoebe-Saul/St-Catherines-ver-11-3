using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryMessagePopup : MonoBehaviour
{
    public static InventoryMessagePopup Instance;

    [Header("UI References")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button closeButton;
    [SerializeField] private float autoHideSeconds = 2f;

    [Header("Preset Text Objects")]
    [SerializeField] private TMP_Text inventoryFullTextObject;
    [SerializeField] private TMP_Text inventoryExpandedTextObject;

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Hide);
        }

        Hide();
    }

    public void Show(string message)
    {
        if (popupRoot == null) return;

        DisableAllPopupTextsExcept(messageText);

        if (messageText != null)
        {
            messageText.gameObject.SetActive(true);
            messageText.text = message;
        }

        ActivatePopup();
    }

    public void ShowTextObject(TMP_Text targetTextObject)
    {
        if (popupRoot == null || targetTextObject == null) return;

        DisableAllPopupTextsExcept(targetTextObject);

        targetTextObject.gameObject.SetActive(true);
        ActivatePopup();
    }

    public void ShowInventoryFull()
    {
        ShowTextObject(inventoryFullTextObject);
    }

    public void ShowInventoryExpanded()
    {
        ShowTextObject(inventoryExpandedTextObject);
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        DisableAllPopupTextsExcept(null);

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    private void DisableAllPopupTextsExcept(TMP_Text keepActiveText)
    {
        Transform searchRoot = popupRoot != null ? popupRoot.transform : transform;
        TMP_Text[] allTexts = searchRoot.GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < allTexts.Length; i++)
        {
            TMP_Text textComp = allTexts[i];
            if (textComp == null || textComp == keepActiveText) continue;

            if (closeButton != null && textComp.transform.IsChildOf(closeButton.transform))
            {
                continue;
            }

            textComp.gameObject.SetActive(false);
        }
    }

    private void ActivatePopup()
    {
        popupRoot.SetActive(true);
        popupRoot.transform.SetAsLastSibling();

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
        }

        if (autoHideSeconds > 0f)
        {
            hideRoutine = StartCoroutine(AutoHideAfterDelay());
        }
    }

    private IEnumerator AutoHideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(autoHideSeconds);
        Hide();
    }
}