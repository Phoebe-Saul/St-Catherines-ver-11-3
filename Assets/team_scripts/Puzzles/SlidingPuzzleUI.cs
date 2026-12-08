using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SlidingPuzzleUI : MonoBehaviour
{
    [Header("UI Root")]
    [SerializeField] private GameObject panelRoot;

    [Header("3x3 Grid (Row-Major: 0..8, 9 Buttons)")]
    [Tooltip("Assign 9 buttons in row-major order (top-left to bottom-right).")]
    [SerializeField] private Button[] tileButtons = new Button[9];
    [SerializeField] private TMP_Text[] tileLabels = new TMP_Text[9];
    [SerializeField] private Image[] tileImages = new Image[9];

    [Header("Optional Tile Sprites (8 Tiles)")]
    [Tooltip("Optional sprites for values 1..8. If left empty, numbered labels are used.")]
    [SerializeField] private Sprite[] tileSprites = new Sprite[8];
    [SerializeField] private Sprite emptySlotSprite;

    [Header("Controls & Feedback")]
    [SerializeField] private Button shuffleButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private int shuffleMoves = 35;

    // 1..8 are tiles, 0 is the empty space. Solved state: [1, 2, 3, 4, 5, 6, 7, 8, 0]
    private readonly int[] board = new int[9];
    private int emptyIndex = 8;
    private CraftsmanGiftBox activeBox;

    private void Awake()
    {
        for (int i = 0; i < tileButtons.Length; i++)
        {
            int index = i;
            if (tileButtons[i] != null)
            {
                tileButtons[i].onClick.AddListener(() => OnTileClicked(index));
            }
        }

        if (shuffleButton != null)
        {
            shuffleButton.onClick.AddListener(ShuffleBoard);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void OpenForBox(CraftsmanGiftBox box)
    {
        activeBox = box;
        ShuffleBoard();

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    public void Close()
    {
        activeBox = null;

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void ShuffleBoard()
    {
        ResetToSolved();

        int previousEmpty = -1;
        for (int move = 0; move < Mathf.Max(10, shuffleMoves); move++)
        {
            int[] neighbors = GetAdjacentIndices(emptyIndex);
            int validCount = 0;

            // Prefer not immediately undoing the last move
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (neighbors[i] != previousEmpty)
                {
                    validCount++;
                }
            }

            int pick = Random.Range(0, validCount > 0 ? validCount : neighbors.Length);
            int chosenIndex = -1;

            if (validCount > 0)
            {
                int seen = 0;
                for (int i = 0; i < neighbors.Length; i++)
                {
                    if (neighbors[i] == previousEmpty) continue;
                    if (seen == pick)
                    {
                        chosenIndex = neighbors[i];
                        break;
                    }
                    seen++;
                }
            }
            else
            {
                chosenIndex = neighbors[pick];
            }

            previousEmpty = emptyIndex;
            SwapWithEmpty(chosenIndex);
        }

        // In case a short shuffle happened to land on solved, nudge once more
        if (IsSolved())
        {
            int[] neighbors = GetAdjacentIndices(emptyIndex);
            if (neighbors.Length > 0)
            {
                SwapWithEmpty(neighbors[0]);
            }
        }

        RefreshUI();

        if (statusText != null)
        {
            statusText.text = "Slide the pieces into order (1–8) to unlatch the box.";
        }
    }

    private void ResetToSolved()
    {
        for (int i = 0; i < 8; i++)
        {
            board[i] = i + 1;
        }
        board[8] = 0;
        emptyIndex = 8;
    }

    private void OnTileClicked(int clickedIndex)
    {
        if (clickedIndex == emptyIndex) return;
        if (!AreAdjacent(clickedIndex, emptyIndex)) return;

        SwapWithEmpty(clickedIndex);
        RefreshUI();

        if (IsSolved())
        {
            CraftsmanGiftBox boxToUnlock = activeBox;
            Close();

            if (boxToUnlock != null)
            {
                boxToUnlock.CompleteUnlock();
            }
        }
    }

    private void SwapWithEmpty(int tileIndex)
    {
        board[emptyIndex] = board[tileIndex];
        board[tileIndex] = 0;
        emptyIndex = tileIndex;
    }

    private static bool AreAdjacent(int a, int b)
    {
        int rowA = a / 3;
        int colA = a % 3;
        int rowB = b / 3;
        int colB = b % 3;

        int rowDiff = Mathf.Abs(rowA - rowB);
        int colDiff = Mathf.Abs(colA - colB);

        return (rowDiff == 1 && colDiff == 0) || (rowDiff == 0 && colDiff == 1);
    }

    private static int[] GetAdjacentIndices(int index)
    {
        int row = index / 3;
        int col = index % 3;

        System.Collections.Generic.List<int> list = new System.Collections.Generic.List<int>(4);
        if (row > 0) list.Add((row - 1) * 3 + col); // Up
        if (row < 2) list.Add((row + 1) * 3 + col); // Down
        if (col > 0) list.Add(row * 3 + (col - 1)); // Left
        if (col < 2) list.Add(row * 3 + (col + 1)); // Right

        return list.ToArray();
    }

    private bool IsSolved()
    {
        for (int i = 0; i < 8; i++)
        {
            if (board[i] != i + 1)
            {
                return false;
            }
        }
        return board[8] == 0;
    }

    private void RefreshUI()
    {
        for (int i = 0; i < tileButtons.Length; i++)
        {
            int val = board[i];
            bool isEmpty = (val == 0);

            if (tileButtons[i] != null)
            {
                tileButtons[i].interactable = !isEmpty;
            }

            if (tileLabels != null && i < tileLabels.Length && tileLabels[i] != null)
            {
                tileLabels[i].text = isEmpty ? "" : val.ToString();
            }

            if (tileImages != null && i < tileImages.Length && tileImages[i] != null)
            {
                if (isEmpty)
                {
                    if (emptySlotSprite != null)
                    {
                        tileImages[i].sprite = emptySlotSprite;
                    }
                }
                else if (tileSprites != null && val - 1 < tileSprites.Length && tileSprites[val - 1] != null)
                {
                    tileImages[i].sprite = tileSprites[val - 1];
                }
            }
        }
    }
}