using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NumberComboDialUI : MonoBehaviour
{
    [Serializable]
    public class DialSlot
    {
        [Header("Active Center Digit")]
        public TMP_Text valueText;

        [Header("Optional Drum Neighbor Readouts (Top / Bottom Rows)")]
        public TMP_Text aboveText;
        public TMP_Text belowText;

        [Header("Controls (Supports All 3 Rows)")]
        public Button[] upButtons;
        public Button[] downButtons;

        [Header("Scroll Detection Area")]
        public RectTransform scrollArea;
    }

    [Header("UI Root")]
    [SerializeField] private GameObject panelRoot;

    [Header("Dials")]
    [SerializeField] private DialSlot[] dials;
    [SerializeField] private int minDigit = 0;
    [SerializeField] private int maxDigit = 9;

    [Header("Actions & Feedback")]
    [SerializeField] private Button enterButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text feedbackText;

    private int[] currentDigits;
    private ComboDoorLock targetDoor;
    private bool isInitialized;

    private void Awake()
    {
        EnsureInitialized();

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void EnsureInitialized()
    {
        if (isInitialized && currentDigits != null) return;

        int count = dials != null ? dials.Length : 0;
        currentDigits = new int[count];

        for (int i = 0; i < count; i++)
        {
            int dialIndex = i;
            DialSlot slot = dials[i];
            if (slot == null) continue;

            if (slot.upButtons != null)
            {
                for (int b = 0; b < slot.upButtons.Length; b++)
                {
                    if (slot.upButtons[b] != null)
                    {
                        slot.upButtons[b].onClick.RemoveAllListeners();
                        slot.upButtons[b].onClick.AddListener(() => StepDial(dialIndex, 1));
                    }
                }
            }

            if (slot.downButtons != null)
            {
                for (int b = 0; b < slot.downButtons.Length; b++)
                {
                    if (slot.downButtons[b] != null)
                    {
                        slot.downButtons[b].onClick.RemoveAllListeners();
                        slot.downButtons[b].onClick.AddListener(() => StepDial(dialIndex, -1));
                    }
                }
            }
        }

        if (enterButton != null)
        {
            enterButton.onClick.RemoveAllListeners();
            enterButton.onClick.AddListener(SubmitCombo);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }

        isInitialized = true;
    }

    private void Update()
    {
        if (panelRoot == null || !panelRoot.activeInHierarchy) return;
        if (Mouse.current == null || dials == null) return;

        float scrollY = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Approximately(scrollY, 0f)) return;

        int step = scrollY > 0f ? 1 : -1;
        Vector2 pointerPos = Mouse.current.position.ReadValue();

        for (int i = 0; i < dials.Length; i++)
        {
            RectTransform targetRect = dials[i] != null
                ? (dials[i].scrollArea != null ? dials[i].scrollArea : (dials[i].valueText != null ? dials[i].valueText.rectTransform : null))
                : null;

            if (targetRect != null && RectTransformUtility.RectangleContainsScreenPoint(targetRect, pointerPos))
            {
                StepDial(i, step);
                break;
            }
        }
    }

    public void OpenForDoor(ComboDoorLock door)
    {
        EnsureInitialized();
        targetDoor = door;

        for (int i = 0; i < currentDigits.Length; i++)
        {
            currentDigits[i] = Mathf.Clamp(minDigit, minDigit, maxDigit);
        }

        RefreshDials();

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
        targetDoor = null;
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void StepDial(int dialIndex, int delta)
    {
        EnsureInitialized();
        if (dials == null || dialIndex < 0 || dialIndex >= currentDigits.Length) return;

        currentDigits[dialIndex] = WrapDigit(currentDigits[dialIndex] + delta);
        RefreshDials();
    }

    public void SubmitCombo()
    {
        if (IsComboCorrect())
        {
            ComboDoorLock doorToOpen = targetDoor;
            SetFeedback("Unlocked!");
            Close();

            if (doorToOpen != null)
            {
                doorToOpen.UnlockDoor();
            }
        }
        else
        {
            SetFeedback("Nothing happened.");
        }
    }

    private int WrapDigit(int value)
    {
        int range = maxDigit - minDigit + 1;
        if (range <= 0) return minDigit;

        int offset = (value - minDigit) % range;
        if (offset < 0) offset += range;
        return minDigit + offset;
    }

    private bool IsComboCorrect()
    {
        if (targetDoor == null || targetDoor.CorrectCode == null) return false;
        int[] expected = targetDoor.CorrectCode;
        if (expected.Length != currentDigits.Length) return false;

        for (int i = 0; i < currentDigits.Length; i++)
        {
            if (currentDigits[i] != expected[i]) return false;
        }

        return true;
    }

    private void RefreshDials()
    {
        if (dials == null || currentDigits == null) return;

        for (int i = 0; i < dials.Length && i < currentDigits.Length; i++)
        {
            DialSlot slot = dials[i];
            if (slot == null) continue;

            int current = currentDigits[i];

            if (slot.valueText != null)
            {
                slot.valueText.text = current.ToString();
            }

            if (slot.aboveText != null)
            {
                slot.aboveText.text = WrapDigit(current + 1).ToString();
            }

            if (slot.belowText != null)
            {
                slot.belowText.text = WrapDigit(current - 1).ToString();
            }
        }
    }

    private void SetFeedback(string message)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
        }
    }
}