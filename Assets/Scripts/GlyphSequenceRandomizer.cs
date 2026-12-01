using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// GlyphSequenceRandomizer.cs
// Put this on an empty "GlyphRandomizer" object in Level 1.
// Every time Level 1 loads, it shuffles the order of the 4 blast door glyphs,
// gives that order to the keypad, and tells the radio operator the new sequence
// (plus an offline backup hint), so the code is different every playthrough.
public class GlyphSequenceRandomizer : MonoBehaviour
{
    [Header("References (found automatically if empty)")]
    [SerializeField] private BlastDoorKeypad keypad;
    [SerializeField] private OllamaNPCChat radioChat;

    [Header("Glyphs (names must match the keypad buttons)")]
    [SerializeField] private string[] glyphNames = { "ANCHOR", "BEACON", "BULKHEAD", "TRENCH" };
    [SerializeField] private string[] glyphShapes = { "Circle with 3 lines", "Triangle with dot", "Square with cross", "Diamond" };

    [Header("Security note hint (rewritten to match this run's code; found automatically if empty)")]
    [SerializeField] private PlayerInventory playerInventory;
    [TextArea(2, 5)]
    [SerializeField]
    private string securityNoteText =
        "NOTE: Sequence begins with {FIRST} (1st) and ends with {LAST} (4th).";

    [Header("Level 1 radio instructions ({NAME} and {SEQUENCE} are filled in automatically)")]
    [TextArea(6, 14)]
    [SerializeField]
    private string level1Instructions =
        "You are {NAME}, the radio operator aboard the ship Meridian on the ocean surface, talking to a repair diver inside Station 84 (300m underwater after an earthquake). " +
        "Stay in character, speak in 1-3 short sentences under 60 words, and never claim to open doors or move items yourself. " +
        "LEVEL 1 MANUAL KEY: Circle with 3 lines = Anchor. Triangle with dot = Beacon. Square with cross = Bulkhead. Diamond = Trench. " +
        "TODAY'S BLAST DOOR OVERRIDE SEQUENCE (it changes every shift): {SEQUENCE}. " +
        "If the player describes the 4 glyphs, identify their names. When they ask for the door code or sequence, give it in exactly this order: {SEQUENCE}. Never give any other order.";

    // This playthrough's order, e.g. TRENCH, ANCHOR, BEACON, BULKHEAD.
    public List<string> CurrentSequence { get; private set; } = new List<string>();

    private IEnumerator Start()
    {
        if (keypad == null) keypad = FindFirstObjectByType<BlastDoorKeypad>();
        if (radioChat == null) radioChat = FindFirstObjectByType<OllamaNPCChat>();
        if (playerInventory == null) playerInventory = FindFirstObjectByType<PlayerInventory>();

        // 1. Shuffle the glyph order (Fisher-Yates shuffle).
        int[] order = { 0, 1, 2, 3 };
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        CurrentSequence.Clear();
        foreach (int index in order)
            CurrentSequence.Add(glyphNames[index]);

        // 2. Give the new code to the keypad.
        if (keypad != null) keypad.SetCorrectCode(CurrentSequence);
        else Debug.LogWarning("GlyphSequenceRandomizer: no BlastDoorKeypad found in the scene.");

        Debug.Log("Blast door sequence this run: " + string.Join(", ", CurrentSequence));

        // 3. Rewrite the security note (read with [1]) so its hint matches this run's first and last glyph.
        if (playerInventory != null)
        {
            playerInventory.securityNoteHint = securityNoteText
                .Replace("{FIRST}", CurrentSequence[0])
                .Replace("{LAST}", CurrentSequence[CurrentSequence.Count - 1]);
        }

        // 4. Wait one frame so the radio finishes its own setup first, then send it the new sequence.
        yield return null;
        if (radioChat == null) yield break;

        string aiName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops");
        if (string.IsNullOrWhiteSpace(aiName)) aiName = "Ops";

        string sequenceText = ReadableSequence();
        string instructions = level1Instructions
            .Replace("{NAME}", aiName.Trim())
            .Replace("{SEQUENCE}", sequenceText);

        radioChat.UpdateMissionContext(instructions, BuildFallbackHint(order));

        // If the Level 1 choice was already saved (e.g. when testing), re-apply it on top of the new instructions.
        if (PlayerPrefs.HasKey(OllamaNPCChat.AlignmentKey))
            radioChat.SetOperatorAlignment(PlayerPrefs.GetInt(OllamaNPCChat.AlignmentKey, 0) == 1);
    }

    // "TRENCH" -> "Trench"
    private static string Pretty(string glyphName)
    {
        return char.ToUpper(glyphName[0]) + glyphName.Substring(1).ToLower();
    }

    // "Trench, Anchor, Beacon, Bulkhead"
    private string ReadableSequence()
    {
        var names = new List<string>();
        foreach (string name in CurrentSequence)
            names.Add(Pretty(name));
        return string.Join(", ", names);
    }

    // Shown by the radio if Ollama is offline, so the puzzle can still be finished.
    private string BuildFallbackHint(int[] order)
    {
        var sb = new StringBuilder("[STATIC / OFFLINE MANUAL BACKUP] Blast Door Sequence: ");
        for (int i = 0; i < order.Length; i++)
        {
            string name = glyphNames[order[i]];
            sb.Append(i + 1).Append("-")
              .Append(char.ToUpper(name[0])).Append(name.Substring(1).ToLower())
              .Append(" (").Append(glyphShapes[order[i]]).Append(")");
            if (i < order.Length - 1) sb.Append(", ");
        }
        sb.Append(".");
        return sb.ToString();
    }
}