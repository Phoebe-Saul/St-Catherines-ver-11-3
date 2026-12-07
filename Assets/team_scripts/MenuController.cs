using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuController : MonoBehaviour
{
    public static bool IsMenuOpen { get; private set; } = false;
    public GameObject menuCanvas;

    public PauseController pauseController;

    void Start()
    {
        if (menuCanvas != null)
        {
            menuCanvas.SetActive(false);
        }
        IsMenuOpen = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (PauseController.IsGamePaused && pauseController != null)
            {
                pauseController.Resume();
            }

            ToggleTabMenu();
        }

        if (menuCanvas != null)
        {
            IsMenuOpen = menuCanvas.activeSelf;
        }
    }

    public void ToggleTabMenu()
    {
        if (menuCanvas == null) return;

        bool willOpen = !menuCanvas.activeSelf;

        if (UIWindowManager.Instance != null)
        {
            if (willOpen)
            {
                UIWindowManager.Instance.OpenTabMenu();
                if (!menuCanvas.activeSelf)
                {
                    menuCanvas.SetActive(true);
                }
            }
            else
            {
                UIWindowManager.Instance.CloseAll();
                if (menuCanvas.activeSelf)
                {
                    menuCanvas.SetActive(false);
                }
            }
        }
        else
        {
            menuCanvas.SetActive(willOpen);
        }

        IsMenuOpen = menuCanvas.activeSelf;
    }
}