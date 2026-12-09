using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class PauseController : MonoBehaviour
{
    public static bool IsGamePaused { get; private set; } = false;

    [Header("UI Panels")]
    public GameObject pauseMenuUI;
    public GameObject pauseButtonsPanel;
    public GameObject confirmationPanel;
    public GameObject settingsMessagePanel;
    public GameObject loadMessagePanel;
    public GameObject loadGamePanel;

    [Header("Other Menus")]
    public GameObject tabMenu;
    public GameObject storageBoxPanel;

    public static void SetPause(bool pause)
    {
        IsGamePaused = pause;
    }

    private bool IsAnyPauseSubpanelOpen()
    {
        return (confirmationPanel != null && confirmationPanel.activeSelf) ||
               (settingsMessagePanel != null && settingsMessagePanel.activeSelf) ||
               (loadMessagePanel != null && loadMessagePanel.activeSelf) ||
               (loadGamePanel != null && loadGamePanel.activeSelf);
    }

    private void ClearSelectedUIButton()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    void Start()
    {
        bool isOpen = (pauseMenuUI != null && pauseMenuUI.activeSelf) || IsAnyPauseSubpanelOpen();
        IsGamePaused = isOpen;
        Time.timeScale = isOpen ? 0f : 1f;
    }

    void Update()
    {
        if (pauseMenuUI != null)
        {
            IsGamePaused = pauseMenuUI.activeSelf || IsAnyPauseSubpanelOpen();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("Esc pressed");

            if (confirmationPanel != null && confirmationPanel.activeSelf)
            {
                HideConfirmation();
                return;
            }
            if (settingsMessagePanel != null && settingsMessagePanel.activeSelf)
            {
                HideSettingsMessage();
                return;
            }
            if (loadMessagePanel != null && loadMessagePanel.activeSelf)
            {
                HideLoadMessage();
                return;
            }
            if (loadGamePanel != null && loadGamePanel.activeSelf)
            {
                HideLoadGamePanel();
                return;
            }

            if (IsGamePaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Resume()
    {
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (loadMessagePanel != null) loadMessagePanel.SetActive(false);
        if (settingsMessagePanel != null) settingsMessagePanel.SetActive(false);
        if (loadGamePanel != null) loadGamePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);

        ClearSelectedUIButton();
        Time.timeScale = 1f;
        IsGamePaused = false;
    }

    public void Pause()
    {
        if (tabMenu != null && tabMenu.activeSelf)
        {
            tabMenu.SetActive(false);
        }
        if (storageBoxPanel != null && storageBoxPanel.activeSelf)
        {
            storageBoxPanel.SetActive(false);
        }
        if (UIWindowManager.Instance != null)
        {
            UIWindowManager.Instance.OpenPauseMenu();
        }

        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (loadMessagePanel != null) loadMessagePanel.SetActive(false);
        if (settingsMessagePanel != null) settingsMessagePanel.SetActive(false);
        if (loadGamePanel != null) loadGamePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(true);
        }

        ClearSelectedUIButton();
        Time.timeScale = 0f;
        IsGamePaused = true;
    }

    public void LoadMenu()
    {
        Debug.Log("Loadmenu");
    }

    public void OpenLoadGamePanel()
    {
        Debug.Log("OpenLoadGamePanel called");

        if (pauseMenuUI != null && !pauseMenuUI.activeSelf)
        {
            pauseMenuUI.SetActive(true);
        }
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (loadMessagePanel != null) loadMessagePanel.SetActive(false);
        if (settingsMessagePanel != null) settingsMessagePanel.SetActive(false);

        if (loadGamePanel != null)
        {
            loadGamePanel.SetActive(true);
            LoadGameUI loadUI = loadGamePanel.GetComponent<LoadGameUI>();
            if (loadUI != null)
            {
                loadUI.RefreshSlots();
            }
        }

        ClearSelectedUIButton();
        Time.timeScale = 0f;
        IsGamePaused = true;
    }

    public void HideLoadGamePanel()
    {
        if (loadGamePanel != null) loadGamePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);

        ClearSelectedUIButton();
        Time.timeScale = 0f;
        IsGamePaused = true;
    }

    public void PromptQuitToMenu()
    {
        if (pauseButtonsPanel != null)
        {
            pauseButtonsPanel.SetActive(false);
        }
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(true);
        }
        ClearSelectedUIButton();
    }

    public void HideConfirmation()
    {
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
        if (pauseButtonsPanel != null)
        {
            pauseButtonsPanel.SetActive(true);
        }
        ClearSelectedUIButton();
    }

    public void PromptLoadMessage()
    {
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
        if (loadMessagePanel != null) loadMessagePanel.SetActive(true);
        ClearSelectedUIButton();
    }

    public void HideLoadMessage()
    {
        if (loadMessagePanel != null) loadMessagePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        ClearSelectedUIButton();
    }

    public void PromptSettingsMessage()
    {
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
        if (settingsMessagePanel != null) settingsMessagePanel.SetActive(true);
        ClearSelectedUIButton();
    }

    public void HideSettingsMessage()
    {
        if (settingsMessagePanel != null) settingsMessagePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        ClearSelectedUIButton();
    }

    public void ConfirmQuitToMenu()
    {
        Time.timeScale = 1f;
        IsGamePaused = false;
        SceneManager.LoadScene("StartMenu");
    }

    public void QuitGame()
    {
        SceneManager.LoadScene("StartMenu");
    }
}