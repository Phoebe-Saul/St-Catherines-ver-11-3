using UnityEngine;
using UnityEngine.UI;

public class TabController : MonoBehaviour
{
    public Image[] tabImages;
    public GameObject[] pages;
    public GameObject tabMenuRoot;

    [Tooltip("Index in 'pages' that corresponds to CodexPage (-1 if none)")]
    public int codexTabIndex = -1;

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
        if (pages == null || tabImages == null) return;
        if (tabNo < 0 || tabNo >= pages.Length || tabNo >= tabImages.Length) return;

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(false);
            if (tabImages[i] != null) tabImages[i].color = Color.grey;
        }

        if (pages[tabNo] != null) pages[tabNo].SetActive(true);
        if (tabImages[tabNo] != null) tabImages[tabNo].color = Color.white;

        if (CodexUIManager.Instance != null && codexTabIndex >= 0)
        {
            CodexUIManager.Instance.SetTabVisible(tabNo == codexTabIndex);
        }
    }
}