using UnityEngine;
using UnityEngine.UI;

public class TabController : MonoBehaviour
{
    public Button[] tabButtons;
    public GameObject[] pages;
    public GameObject tabMenuRoot;

    [Header("Optional Button State Colors")]
    public bool applyStateColors = false;
    public Color inactiveGraphicColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    public Color activeGraphicColor = Color.white;

    [Tooltip("Index in 'pages' that corresponds to CodexPage (-1 if none)")]
    public int codexTabIndex = -1;

    [Tooltip("Index in 'pages' that corresponds to MapPage (-1 if none)")]
    public int mapTabIndex = -1;

    void Start()
    {
        ActivateTab(0);
    }

    public void OpenMenuAndTab(int tabNo)
    {
        if (UIWindowManager.Instance != null)
        {
            UIWindowManager.Instance.OpenTabMenu();
        }
        else if (tabMenuRoot != null)
        {
            tabMenuRoot.SetActive(true);
        }

        ActivateTab(tabNo);
    }

    public void ToggleTabMenu()
    {
        if (UIWindowManager.Instance != null)
        {
            UIWindowManager.Instance.ToggleTabMenu();
        }
        else if (tabMenuRoot != null)
        {
            tabMenuRoot.SetActive(!tabMenuRoot.activeSelf);
        }
    }

    public void ActivateTab(int tabNo)
    {
        if (pages == null || tabButtons == null) return;
        if (tabNo < 0 || tabNo >= pages.Length || tabNo >= tabButtons.Length) return;

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(false);

            if (applyStateColors && tabButtons[i] != null && tabButtons[i].targetGraphic != null)
            {
                tabButtons[i].targetGraphic.color = inactiveGraphicColor;
            }
        }

        if (pages[tabNo] != null) pages[tabNo].SetActive(true);

        if (applyStateColors && tabButtons[tabNo] != null && tabButtons[tabNo].targetGraphic != null)
        {
            tabButtons[tabNo].targetGraphic.color = activeGraphicColor;
        }

        if (CodexUIManager.Instance != null && codexTabIndex >= 0)
        {
            CodexUIManager.Instance.SetTabVisible(tabNo == codexTabIndex);
        }

        if (MapUIManager.Instance != null && mapTabIndex >= 0)
        {
            MapUIManager.Instance.SetTabVisible(tabNo == mapTabIndex);
        }
    }
}