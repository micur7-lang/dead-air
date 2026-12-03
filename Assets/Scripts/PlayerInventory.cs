using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInventory : MonoBehaviour
{
    [Header("HUD")]
    public TextMeshProUGUI inventoryHudText;
    public HudMessage hudMessage;
    [TextArea(1, 2)]
    public string levelObjective = "Use your companion and the glyphs descriptions to unlock the blast door.";

    [Header("Level 1: Security Note Hint")]
    [TextArea(2, 4)]
    //Hint given if the Player finds the Security Note and presses [1] to read it.
    public string securityNoteHint = "NOTE: Sequence begins with ANCHOR (1st) and ends with TRENCH (4th).";

    private HashSet<string> items = new HashSet<string>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        if (hudMessage == null)
            hudMessage = FindFirstObjectByType<HudMessage>();
        UpdateHUD();
    }

    // Update is called once per frame
    private void Update()
    {
        // Press [1] to read the Security Note once picked up
        if (Keyboard.current.digit1Key.wasPressedThisFrame && items.Contains("Security Note"))
        {
            if (hudMessage != null) // Check if hudMessage is not null before calling Show
                hudMessage.Show(securityNoteHint); // Show the hint on the HUD.
        }
    }

    public void AddItem(string itemName)
    {
        items.Add(itemName);

        if (hudMessage != null) // Check if hudMessage is not null before calling Show
        {
            if (itemName == "Security Note")
                hudMessage.Show("PICKED UP: SECURITY NOTE — PRESS [1] TO READ");
            else
                hudMessage.Show("PICKED UP: " + itemName.ToUpper());
        }

        UpdateHUD();
    }

    public bool HasItem(string itemName) // Check if the player has a specific item in their inventory
    {
        return items.Contains(itemName);
    }

    public bool ConsumeItem(string itemName) // Remove an item from the inventory if it exists, after usage
    {
        if (!items.Remove(itemName))
            return false;

        UpdateHUD();
        return true;
    }

    private void UpdateHUD()
    {
        if (inventoryHudText == null)
            return;

        string objectiveLine = string.IsNullOrWhiteSpace(levelObjective) // Check if the levelObjective is empty or whitespace
            ? ""
            : "\nOBJECTIVE: " + levelObjective; // Adds the objective line to the HUD if it's not empty

        if (items.Count == 0)
        {
            inventoryHudText.text = "INVENTORY: [Empty]" + objectiveLine;
            return;
        }

        List<string> display = new List<string>();
        foreach (string item in items)
        {
            if (item == "Security Note")
                display.Add("[1] Security Note");
            else
                display.Add(item);
        }

        inventoryHudText.text = "INVENTORY: " + string.Join(" | ", display) + objectiveLine; // Join the items with a separator and add the objective line
    }
}