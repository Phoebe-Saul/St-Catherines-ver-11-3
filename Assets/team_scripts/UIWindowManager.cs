using UnityEngine;

public class UIWindowManager : MonoBehaviour
{
    public static UIWindowManager Instance { get; private set; }

    [Header("Exclusive Windows (Visual Panels Only)")]
    [SerializeField] private GameObject storageBoxPanel;
    [SerializeField] private GameObject tabMenuPanel;
    [SerializeField] private GameObject pauseMenuPanel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void OpenStorageBox()
    {
        Time.timeScale = 1f;
        PauseController.SetPause(false);
        SetActiveWindow(storageBoxPanel);
    }

    public void CloseStorageBox()
    {
        if (storageBoxPanel != null && storageBoxPanel.activeSelf)
        {
            storageBoxPanel.SetActive(false);
        }
    }

    public void OpenTabMenu()
    {
        Time.timeScale = 1f;
        PauseController.SetPause(false);
        SetActiveWindow(tabMenuPanel);
    }

    public void ToggleTabMenu()
    {
        if (tabMenuPanel != null && tabMenuPanel.activeInHierarchy)
        {
            CloseAll();
        }
        else
        {
            OpenTabMenu();
        }
    }

    public void OpenPauseMenu()
    {
        SetActiveWindow(pauseMenuPanel);
    }

    public void CloseAll()
    {
        Time.timeScale = 1f;
        PauseController.SetPause(false);
        SetActiveWindow(null);
    }

    public bool IsAnyWindowOpen()
    {
        return (storageBoxPanel != null && storageBoxPanel.activeInHierarchy) ||
               (tabMenuPanel != null && tabMenuPanel.activeInHierarchy) ||
               (pauseMenuPanel != null && pauseMenuPanel.activeInHierarchy);
    }

    private void SetActiveWindow(GameObject activeTarget)
    {
        SetIfChanged(storageBoxPanel, activeTarget == storageBoxPanel);
        SetIfChanged(tabMenuPanel, activeTarget == tabMenuPanel);
        SetIfChanged(pauseMenuPanel, activeTarget == pauseMenuPanel);
    }

    private static void SetIfChanged(GameObject panel, bool shouldBeActive)
    {
        if (panel != null && panel.activeSelf != shouldBeActive)
        {
            panel.SetActive(shouldBeActive);
        }
    }
}