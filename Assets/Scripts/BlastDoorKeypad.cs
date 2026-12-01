using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactable security keypad next to the Blast Door.
// Pressing [E] opens a 4-symbol HUD keypad where the player enters the 4-glyph override sequence.
// The order is shuffled every playthrough by GlyphSequenceRandomizer (if it's in the scene).
public class BlastDoorKeypad : MonoBehaviour, IInteractable
{
    [Header("Door & Player References")]
    [SerializeField] private BlastDoorController blastDoor;
    [SerializeField] private FirstPersonController playerController;

    [Header("Keypad HUD UI")]
    [SerializeField] private GameObject keypadPanel;
    [SerializeField] private TMP_Text sequenceDisplayText;
    [SerializeField] private TMP_Text feedbackStatusText;

    [Header("Required 4-Symbol Code")]
    [SerializeField]
    private List<string> correctCode = new List<string>
    {
        "ANCHOR",
        "BEACON",
        "BULKHEAD",
        "TRENCH"
    };

    private readonly List<string> enteredSequence = new List<string>();
    private bool isUnlocked = false;

    // Supplies the "[E]" interaction prompt shown when looking at the door terminal.
    public string GetPromptText()
    {
        return isUnlocked ? "Blast Door Unlocked" : "Access Blast Door Keypad";
    }

    // Opens the keypad HUD when the player presses [E] on the terminal.
    public void Interact()
    {
        if (isUnlocked || keypadPanel == null) return;
        OpenKeypad();
    }

    // Update is called once per frame
    private void Update() // Allows pressing [Tab] while the keypad UI is open to close it and return to movement.
    {
        if (keypadPanel != null && keypadPanel.activeSelf && Keyboard.current != null)
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                CloseKeypad();
            }
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Displays the keypad panel, resets any previous input, and unlocks the mouse cursor to click buttons.
    public void OpenKeypad()
    {
        ClearSequence();
        if (feedbackStatusText != null)
            feedbackStatusText.text = "ENTER 4-GLYPH OVERRIDE SEQUENCE";

        keypadPanel.SetActive(true);
        if (playerController != null) playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Hides the keypad panel, re-locks the cursor, and restores first-person movement.
    public void CloseKeypad()
    {
        if (keypadPanel != null) keypadPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerController != null) playerController.enabled = true;
    }

    // Hook each of the 4 UI buttons (ANCHOR, BEACON, BULKHEAD, TRENCH) to this method in the Inspector.
    public void PressSymbolButton(string symbolName)
    {
        if (isUnlocked || enteredSequence.Count >= 4) return;

        enteredSequence.Add(symbolName.ToUpper());
        UpdateDisplay();

        // Automatically validate once 4 symbols have been entered
        if (enteredSequence.Count == 4)
        {
            ValidateCode();
        }
    }

    // Called by GlyphSequenceRandomizer at the start of the level to set this playthrough's code.
    public void SetCorrectCode(List<string> newCode)
    {
        if (newCode == null || newCode.Count != 4) return;

        correctCode = new List<string>();
        foreach (string symbol in newCode)
            correctCode.Add(symbol.ToUpper());
    }

    // Clears the current entered symbols so the player can retry.
    public void ClearSequence()
    {
        enteredSequence.Clear();
        UpdateDisplay();
    }

    // Updates the HUD readout showing the 4 slots (e.g., "[ ANCHOR ] [ BEACON ] [ --- ] [ --- ]").
    private void UpdateDisplay()
    {
        if (sequenceDisplayText == null) return;

        string[] slots = new string[4];
        for (int i = 0; i < 4; i++)
        {
            slots[i] = i < enteredSequence.Count ? enteredSequence[i] : "---";
        }
        sequenceDisplayText.text = $"[ {slots[0]} ]  [ {slots[1]} ]  [ {slots[2]} ]  [ {slots[3]} ]";
    }

    // Checks if the 4 entered symbols match this playthrough's sequence in exact order.
    private void ValidateCode()
    {
        for (int i = 0; i < 4; i++)
        {
            if (enteredSequence[i] != correctCode[i])
            {
                if (feedbackStatusText != null)
                    feedbackStatusText.text = "ACCESS DENIED — INVALID SEQUENCE";
                ClearSequence();
                return;
            }
        }

        // Success! Unlock door, close keypad, and slide the blast door open.
        isUnlocked = true;
        if (feedbackStatusText != null)
            feedbackStatusText.text = "SEQUENCE ACCEPTED — OPENING BLAST DOOR";

        if (blastDoor != null)
            blastDoor.UnlockAndOpenDoor();

        Invoke(nameof(CloseKeypad), 0.9f);
    }
}