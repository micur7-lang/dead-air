using TMPro;
using UnityEngine;

// Allows the player to inspect a physical clue (like a carved wall glyph)
// and view its description on the shared HUD inspection panel.
public class InspectableClue : MonoBehaviour, IInteractable
{
    [Header("Prompt & Clue Details")]
    [SerializeField] private string promptLabel = "Inspect Wall Glyph"; // The action text shown next to "[E]" when the player aims at an object.
    [SerializeField] private string clueTitle = "CARVED WALL GLYPH"; // The title text shown on the inspection panel when the player inspects an object.
    [TextArea(3, 6)]
    [SerializeField] private string clueDescription = "A etched metal plate showing a Circle intersected by 3 horizontal lines."; // The description text shown on the inspection panel when the player inspects an object.

    [Header("Shared Inspection UI")]
    [SerializeField] private GameObject inspectPanel;
    [SerializeField] private TMP_Text inspectTitleText;
    [SerializeField] private TMP_Text inspectBodyText;

    // Supplies the action text shown next to "[E]" when the player aims at this clue.
    public string GetPromptText() => promptLabel;

    // Lets other scripts change the clue text at runtime (e.g. the security note matching the shuffled door code).
    public void SetDescription(string newDescription)
    {
        clueDescription = newDescription;
    }

    public void Interact()
    {
        if (inspectPanel == null) return;

        // Toggle closed if already viewing this clue, otherwise open & update text
        if (inspectPanel.activeSelf && inspectTitleText.text == clueTitle)
        {
            inspectPanel.SetActive(false);
            return;
        }

        inspectTitleText.text = clueTitle;
        inspectBodyText.text = clueDescription + "\n\n<size=80%>[E] Close   |   [T] Radio Ops</size>";
        inspectPanel.SetActive(true);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}