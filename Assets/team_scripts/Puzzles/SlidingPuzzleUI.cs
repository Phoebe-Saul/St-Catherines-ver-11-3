using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SlidingPuzzleUI : MonoBehaviour
{
    [Header("UI Root")]
    [SerializeField] private GameObject panelRoot;

    [Header("3x3 Grid (Row-Major: 0..8, 9 Buttons)")]
    [Tooltip("Assign 9 buttons in row-major order (0..8: top-left to bottom-right).")]
    [SerializeField] private Button[] tileButtons = new Button[9];
    [SerializeField] private TMP_Text[] tileLabels = new TMP_Text[9];
    [SerializeField] private Image[] tileImages = new Image[9];

    [Header("Tile Sprites in Solved Order (Pieces 1..8)")]
    [Tooltip("Assign 8 sprites for pieces 1..8 in SOLVED order. Index 8 (9th slot) is empty (0).")]
    [SerializeField] private Sprite[] tileSprites = new Sprite[8];
    [SerializeField] private Sprite emptySlotSprite;

    [Header("Selection Tint")]
    [SerializeField] private Color normalTileColor = Color.white;
    [SerializeField] private Color selectedTileColor = new Color(0.72f, 0.72f, 0.72f, 1f);

    [Header("Preset Board (Solvable)")]
    [Tooltip("9 values using each of 0..8 once. 0 = empty space. Must be solvable (even inversion count).")]
    [SerializeField] private int[] presetBoard = new int[9] { 1, 2, 3, 4, 5, 6, 0, 7, 8 };

    [Header("Controls & Feedback")]
    [SerializeField] private Button resetButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text statusText;

    // Solved state is strictly [1, 2, 3, 4, 5, 6, 7, 8, 0]
    private readonly int[] board = new int[9];
    private int emptyIndex = 8;
    private int selectedIndex = -1;
    private bool hasStartedSession;
    private bool isAlreadySolved;
    private CraftsmanGiftBox activeBox;

    private void Awake()
    {
        for (int i = 0; i < 9; i++)
        {
            if (tileButtons != null && i < tileButtons.Length && tileButtons[i] != null)
            {
                int index = i;
                tileButtons[i].onClick.RemoveAllListeners();
                tileButtons[i].onClick.AddListener(() => OnTileClicked(index));
            }
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(ResetToPreset);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void Start()
    {
        if (!hasStartedSession)
        {
            LoadPresetBoard();
            selectedIndex = -1;
            hasStartedSession = true;
            RefreshUI();
        }
    }

    public void OpenForBox(CraftsmanGiftBox box)
    {
        activeBox = box;
        selectedIndex = -1;

        if (!hasStartedSession || isAlreadySolved)
        {
            LoadPresetBoard();
            hasStartedSession = true;
            isAlreadySolved = false;
            SetStatus("Select a piece, then click an adjacent empty space to slide it.");
        }
        else
        {
            SetStatus("Progress saved. Select a piece, then click an adjacent empty space.");
        }

        RefreshUI();

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void Close()
    {
        selectedIndex = -1;
        activeBox = null;
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void ResetToPreset()
    {
        LoadPresetBoard();
        selectedIndex = -1;
        hasStartedSession = true;
        isAlreadySolved = false;
        SetStatus("Puzzle reset. Select a piece, then click an adjacent empty space.");
        RefreshUI();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void LoadPresetBoard()
    {
        int[] fallbackBoard = { 1, 2, 3, 4, 5, 6, 0, 7, 8 };
        int[] source = IsValidBoard(presetBoard) ? presetBoard : fallbackBoard;

        emptyIndex = -1;
        for (int i = 0; i < 9; i++)
        {
            board[i] = source[i];
            if (board[i] == 0)
            {
                emptyIndex = i;
            }
        }

        if (emptyIndex < 0)
        {
            for (int i = 0; i < 9; i++) board[i] = fallbackBoard[i];
            emptyIndex = 6;
        }
    }

    private static bool IsValidBoard(int[] arr)
    {
        if (arr == null || arr.Length != 9) return false;
        bool[] seen = new bool[9];
        for (int i = 0; i < 9; i++)
        {
            int val = arr[i];
            if (val < 0 || val > 8 || seen[val]) return false;
            seen[val] = true;
        }
        return true;
    }

    private void OnTileClicked(int clickedIndex)
    {
        if (clickedIndex < 0 || clickedIndex >= 9) return;

        // Clicking the empty slot moves a selected adjacent tile into it
        if (clickedIndex == emptyIndex)
        {
            if (selectedIndex >= 0 && selectedIndex < 9 && board[selectedIndex] != 0 && AreAdjacent(selectedIndex, emptyIndex))
            {
                int movingTileIndex = selectedIndex;
                board[emptyIndex] = board[movingTileIndex];
                board[movingTileIndex] = 0;
                emptyIndex = movingTileIndex;
                selectedIndex = -1;

                RefreshUI();
                CheckSolved();
            }
            else
            {
                selectedIndex = -1;
                RefreshUI();
            }
            return;
        }

        // Clicking a non-empty tile selects/deselects it
        if (selectedIndex == clickedIndex)
        {
            selectedIndex = -1;
        }
        else
        {
            selectedIndex = clickedIndex;
        }

        RefreshUI();
    }

    private void CheckSolved()
    {
        if (!IsSolved()) return;

        isAlreadySolved = true;
        selectedIndex = -1;
        CraftsmanGiftBox boxToUnlock = activeBox;
        Close();

        if (boxToUnlock != null)
        {
            boxToUnlock.CompleteUnlock();
        }
    }

    private static bool AreAdjacent(int a, int b)
    {
        int rowA = a / 3;
        int colA = a % 3;
        int rowB = b / 3;
        int colB = b % 3;
        return (Mathf.Abs(rowA - rowB) + Mathf.Abs(colA - colB)) == 1;
    }

    private bool IsSolved()
    {
        for (int i = 0; i < 8; i++)
        {
            if (board[i] != i + 1) return false;
        }
        return board[8] == 0;
    }

    private void RefreshUI()
    {
        for (int i = 0; i < 9; i++)
        {
            int val = board[i];
            bool isEmpty = (val == 0);
            bool isSelected = (!isEmpty && i == selectedIndex);

            if (tileButtons != null && i < tileButtons.Length && tileButtons[i] != null)
            {
                tileButtons[i].interactable = true;
            }

            Sprite spriteToShow = null;
            if (isEmpty)
            {
                spriteToShow = emptySlotSprite;
            }
            else if (tileSprites != null && val - 1 >= 0 && val - 1 < tileSprites.Length)
            {
                spriteToShow = tileSprites[val - 1];
            }

            bool hasSprite = spriteToShow != null;

            if (tileImages != null && i < tileImages.Length && tileImages[i] != null)
            {
                tileImages[i].sprite = spriteToShow;
                // Keep Image enabled so the Button still catches raycasts even when empty or sprite-less
                tileImages[i].enabled = true;

                if (isEmpty)
                {
                    Color transparentColor = normalTileColor;
                    transparentColor.a = 0f;
                    tileImages[i].color = transparentColor;
                }
                else
                {
                    tileImages[i].color = isSelected ? selectedTileColor : normalTileColor;
                }
            }

            if (tileLabels != null && i < tileLabels.Length && tileLabels[i] != null)
            {
                tileLabels[i].gameObject.SetActive(!isEmpty && !hasSprite);
                tileLabels[i].text = (!isEmpty && !hasSprite) ? val.ToString() : string.Empty;
            }
        }
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
        {
            statusText.text = msg;
        }
    }
}