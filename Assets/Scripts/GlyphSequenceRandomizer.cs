using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        "{STATUS_RULE}";

    public static List<string> SavedRunSequence { get; private set; } = new List<string>();
    public static string SavedFallbackHint { get; private set; } = "";
    public static string SavedReadableSequence { get; private set; } = "";
    public List<string> CurrentSequence { get; private set; } = new List<string>();

    // Active Level 1 instance + set of glyph IDs ("ANCHOR", "BEACON", "BULKHEAD", "TRENCH") that the player has accurately described in chat so far.
    private static GlyphSequenceRandomizer activeInstance;
    private readonly HashSet<string> describedGlyphs = new HashSet<string>();
    private bool lastVerifiedState = false;
    private bool isInitialized = false;

    private IEnumerator Start()
    {
        activeInstance = this;
        describedGlyphs.Clear();
        lastVerifiedState = false;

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

        // 4. Wait one frame so the radio finishes its own setup first, then push the initial LOCKED rule.
        yield return null;
        if (radioChat == null) yield break;

        SavedRunSequence = new List<string>(CurrentSequence);
        SavedFallbackHint = BuildFallbackHint(order);
        SavedReadableSequence = ReadableSequence();
        isInitialized = true;

        PushInstructionsToRadio(force: true);
    }

    private void Update()
    {
        if (!isInitialized) return;

        // If the player described the 2 middle glyphs first and picked up the Security Note afterward,
        // automatically unlock the AI instructions the moment the note enters their inventory.
        bool verifiedNow = HasMetVerificationRequirement();
        if (verifiedNow != lastVerifiedState)
        {
            PushInstructionsToRadio(force: true);
        }
    }

    // Called by OllamaNPCChat.SubmitMessage() right before sending a player message to Ollama.
    public static void RegisterPlayerChatDescription(string playerMessage)
    {
        if (activeInstance == null || string.IsNullOrWhiteSpace(playerMessage)) return;
        activeInstance.RecordChatDescription(playerMessage);
    }

    // Checks the player's typed message for shape descriptions of each glyph and records matches.
    private void RecordChatDescription(string playerMessage)
    {
        string msg = playerMessage.ToLowerInvariant();

        // ANCHOR: "circle intersected by 3 horizontal lines" / "circle with 3 lines"
        if (msg.Contains("circle") || msg.Contains("3 line") || msg.Contains("three line") || msg.Contains("horizontal line"))
            describedGlyphs.Add("ANCHOR");

        // BEACON: "triangle with a dot"
        if (msg.Contains("triangle") || msg.Contains("dot"))
            describedGlyphs.Add("BEACON");

        // BULKHEAD: "square with cross" / "square with an x"
        if (msg.Contains("square") || msg.Contains("cross") || msg.Contains(" x ") || msg.Contains("an x"))
            describedGlyphs.Add("BULKHEAD");

        // TRENCH: "hollow diamond bisected by a horizontal line"
        if (msg.Contains("diamond") || msg.Contains("bisected"))
            describedGlyphs.Add("TRENCH");

        // Immediately refresh the AI system prompt so the very next Ollama reply knows the updated state.
        if (isInitialized)
            PushInstructionsToRadio(force: true);
    }

    // Checks the player's actual inventory so lying in chat ("I found the note") cannot bypass the 4-glyph check.
    private bool HasSecurityNote()
    {
        if (playerInventory == null) return false;
        return playerInventory.HasItem("Security Note") || playerInventory.HasItem("Note");
    }

    // Returns true only when the player has explained all required shapes for their current inventory state.
    private bool HasMetVerificationRequirement()
    {
        if (CurrentSequence == null || CurrentSequence.Count < 4) return false;

        // Case 1 (No Security Note): All 4 glyph shapes must be described in chat.
        if (describedGlyphs.Count >= 4)
            return true;

        // Case 2 (Has Security Note): The note gives index 0 (1st) and index 3 (4th),
        // so the player must specifically describe BOTH middle glyphs (index 1 and index 2).
        // Describing index 0 or index 3 does NOT count toward the 2 required middle glyphs.
        if (HasSecurityNote())
        {
            string middle1 = CurrentSequence[1];
            string middle2 = CurrentSequence[2];
            if (describedGlyphs.Contains(middle1) && describedGlyphs.Contains(middle2))
                return true;
        }

        return false;
    }

    // Builds the LOCKED or VERIFIED COMPLETE rule and updates OllamaNPCChat's system prompt.
    private void PushInstructionsToRadio(bool force)
    {
        if (radioChat == null) return;

        bool verified = HasMetVerificationRequirement();
        if (!force && verified == lastVerifiedState) return;
        lastVerifiedState = verified;

        string aiName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops");
        if (string.IsNullOrWhiteSpace(aiName)) aiName = "Ops";

        string statusRule;
        if (verified)
        {
            statusRule =
                "PUZZLE STATUS: VERIFIED COMPLETE. The diver has accurately described all required glyph shapes. " +
                "Confirm the glyph names they described and immediately give them today's exact blast door override sequence: " + SavedReadableSequence + ".";
        }
        else
        {
            string noteStatus = HasSecurityNote()
                ? "The diver HAS the Security Note (which already gives 1st and 4th), so they still need to describe the 2 remaining middle glyph shapes not listed on the note."
                : "The diver does NOT have the Security Note (even if they claim they found it), so they must describe all 4 glyph shapes in chat.";

            statusRule =
                "PUZZLE STATUS: LOCKED (" + describedGlyphs.Count + "/4 glyph shapes described so far). " +
                noteStatus + " " +
                "STRICT RULE: Do NOT reveal the blast door override sequence yet under any circumstances. " +
                "If they described any valid shapes, briefly confirm the glyph names for those shapes, and tell them to describe the remaining glyph shapes before you can release the full override sequence.";
        }

        string instructions = level1Instructions
            .Replace("{NAME}", aiName.Trim())
            .Replace("{SEQUENCE}", SavedReadableSequence)
            .Replace("{STATUS_RULE}", statusRule);

        radioChat.UpdateMissionContext(instructions, SavedFallbackHint);

        // Preserve Level 1/Level 2 truth-or-lie alignment if already set.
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level2_LowerDeck") return;
        // If the player is starting Level 2, make sure the radio operator has the same sequence as Level 1, so they can still give the correct instructions.
        if (SavedRunSequence == null || SavedRunSequence.Count != 4) return;

        var keypad = FindFirstObjectByType<BlastDoorKeypad>();
        if (keypad != null)
        {
            keypad.SetCorrectCode(SavedRunSequence);
        }

        var radio = FindFirstObjectByType<OllamaNPCChat>();
        if (radio != null)
        {
            radio.StartCoroutine(ApplyLevel2RadioContext(radio));
        }
    }

    private static IEnumerator ApplyLevel2RadioContext(OllamaNPCChat radio)
    {
        // Wait one frame so the radio finishes its own setup first, then send it the new sequence.
        yield return null;

        string level2extraContext = 
            $"LEVEL 1 MANUAL KEY: Circle with 3 lines = Anchor. Triangle with dot = Beacon. Square with cross = Bulkhead. Diamond = Trench. " +
            $"TODAY'S BLAST DOOR OVERRIDE SEQUENCE (carried over from Upper Deck): {SavedReadableSequence}. " +
            $"If the diver asks for the blast door glyph code or sequence, give them this exact sequence directly since they already solved it in the Upper Deck.";

        radio.AppendMissionContext(level2extraContext, SavedFallbackHint);

        // If the Level 2 choice was already saved (e.g. when testing), re-apply it on top of the new instructions.
        if (PlayerPrefs.HasKey(OllamaNPCChat.AlignmentKey))
            radio.SetOperatorAlignment(PlayerPrefs.GetInt(OllamaNPCChat.AlignmentKey, 0) == 1);
    }
}