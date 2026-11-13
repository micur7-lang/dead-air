// IInteractable.cs
// Allows the player to look at and interact with objects using [E]
// (such as wall glyphs, data logs, fuses, or the blast door keypad).
public interface IInteractable
{
    // Displays the prompt text for an object when the player looks at it
    // (for example: "Inspect Wall Glyph" -> shown on screen as "[E] Inspect Wall Glyph").
    string GetPromptText();

    // Runs the object's interaction behavior when the player presses [E] while looking at it.
    void Interact();
}