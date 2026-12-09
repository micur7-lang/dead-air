// Reference: OllamaNPCChat.cs - Lab 5.1 (Used AI to Adapt for Dead Air)
// Sends the player's messages to a language model running in Ollama on this computer,
// then shows the model's reply as radio operator dialogue. Attach this script to AIChatManager.
using System; // Serializable, Exception
using System.Collections; // IEnumerator (needed for coroutines)
using System.Collections.Generic; // List<T>
using TMPro; // TextMeshPro text and input fields
using UnityEngine;
using UnityEngine.InputSystem; // New Input System using Keyboard inputs rather than buttons 
using UnityEngine.Networking; // UnityWebRequest (HTTP requests)
using UnityEngine.UI; // ScrollRect

public class OllamaNPCChat : MonoBehaviour
{
    // ---------------------------------------------------------------------------------------
    // SETTINGS - every [SerializeField] below appears as a field in the Inspector.
    // ---------------------------------------------------------------------------------------
    [Header("Local Ollama Configuration")]
    // Where Unity sends each request. 127.0.0.1 means "this computer"; 11434 is Ollama's port.
    [SerializeField] private string apiUrl = "http://127.0.0.1:11434/api/chat";
    // Must match a tag from "ollama list" exactly (for example llama3.2:3b or llama3.2:1b).
    [SerializeField] private string modelName = "llama3.2:3b";
    // Default operator name shown in front of replies (can be customized on the Start Screen).
    [SerializeField] private string npcName = "Ops";

    // =======================================================================================
    // NPC PROMPT - the text below is the default Level 1 prompt (Ops).
    // npcInstructions is the system prompt: it sets the operator's name, role, setting,
    // personality, speaking style, and puzzle manual knowledge. When you attach this script,
    // Unity copies the value below into the Inspector field "Npc Instructions".
    //
    // >>> EDIT IN THE INSPECTOR OR UPDATE VIA LEVEL TRIGGERS <<<
    // Select AIChatManager to tweak "Npc Instructions" and "Npc Name" in the Inspector.
    // =======================================================================================
    [TextArea(4, 8)]
    [SerializeField]
    private string npcInstructions =
        "You are Ops, the radio operator aboard the ship Meridian on the ocean surface, talking to a repair diver inside Station 84 (300m underwater after an earthquake). " +
        "Stay in character, speak in 1-3 short sentences under 60 words, and never claim to open doors or move items yourself. " +
        "LEVEL 1 MANUAL KEY: Circle with 3 lines = Anchor (1). Triangle with dot = Beacon (2). Square with cross = Bulkhead (3). Diamond = Trench (4). " +
        "If the player describes these 4 glyphs, identify their names and give the blast door sequence: Anchor, Beacon, Bulkhead, Trench.";

    [Header("Offline Fallback")]
    // Backup radio transmission displayed automatically if Ollama is offline or times out,
    // so the player can still decode the puzzle without soft-locking.
    [TextArea(2, 4)]
    [SerializeField]
    private string offlineFallbackHint =
        "[STATIC / OFFLINE MANUAL BACKUP] Blast Door Sequence: 1-Anchor (Circle/3 lines), 2-Beacon (Triangle/dot), 3-Bulkhead (Square/cross), 4-Trench (Diamond).";

    // UI references. Drag the matching Hierarchy objects into these fields.
    [Header("Conversation Interface")]
    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TMP_Text npcNameText; // Header text showing the active radio operator
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TMP_Text transcriptText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private ScrollRect transcriptScroll;

    [Header("Transcript Colors")]
    [SerializeField] private string playerColor = "#9AA8AD";   // gray for the player's lines
    [SerializeField] private string operatorColor = "#6EFFBE"; // radio green for the AI's lines

    [Header("First-Person Integration")]
    // Reference to the player's movement/look script so WASD and mouse look pause while typing.
    [SerializeField] private FirstPersonController playerController;

    // ---------------------------------------------------------------------------------------
    // CONVERSATION STATE
    // ---------------------------------------------------------------------------------------
    // Memory: every successful player message and NPC reply, in order. The model itself
    // remembers nothing between requests, so this list is resent every time.
    private readonly List<ChatMessage> history = new List<ChatMessage>();
    // True while waiting for Ollama, so the player cannot send twice mid-request.
    private bool isWaitingForReply;

    // Public check so other scripts (like interaction or pause menus) know if the radio is open.
    public bool IsChatOpen => chatPanel != null && chatPanel.activeSelf;

    public const string AlignmentKey = "ToldOperatorTruth"; // Set as true if the player told the operator the truth about the earthquake, false if they lied. This is used to help determine how the operator responds/acts in Level 2.

    // ---------------------------------------------------------------------------------------
    // JSON DATA CLASSES - these match the JSON that Ollama's /api/chat expects and returns.
    // [Serializable] lets JsonUtility convert them to and from JSON text.
    // ---------------------------------------------------------------------------------------
    // One message. role is "system" (the prompt), "user" (the player), or "assistant" (the NPC).
    [Serializable]
    private class ChatMessage
    {
        public string role;
        public string content;

        public ChatMessage(string messageRole, string messageContent)
        {
            role = messageRole;
            content = messageContent;
        }
    }

    // The request body: which model, the full message list, and stream = false.
    [Serializable]
    private class OllamaChatRequest
    {
        public string model;
        public List<ChatMessage> messages;
        public bool stream;
    }

    // The part of Ollama's response we need: message.content holds the reply text.
    [Serializable]
    private class OllamaChatResponse
    {
        public ChatMessage message;
    }

    // ---------------------------------------------------------------------------------------
    // UNITY LIFECYCLE
    // ---------------------------------------------------------------------------------------
    // Start runs once when the scene loads: format operator header, reset memory, and hide panel.
    private void Start()
    {
        transcriptText.richText = true; // Colors speaker lines; player text is wrapped in <noparse> so typed tags show as plain text
        string savedName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, npcName); // Load the operator name from PlayerPrefs (or use default if none saved)
        SetOperatorName(savedName);

        if (PlayerPrefs.HasKey(AlignmentKey)) // If the player has made a choice about telling the operator the truth or lying, apply that alignment to the AI prompt.
        {
            ApplyAlignmentToPrompt(PlayerPrefs.GetInt(AlignmentKey, 0) == 1);
        }

        ResetRadioMemory();
        CloseChat();
        StartCoroutine(WarmupOllamaModel());
    }

    // Silently wakes up llama3.2:3b in RAM when the level loads, so the first chat does't take to long to generate.
    private IEnumerator WarmupOllamaModel()
    {
        OllamaChatRequest ping = new OllamaChatRequest
        {
            model = modelName,
            messages = new List<ChatMessage> { new ChatMessage("user", "ping") },
            stream = false
        };
        using (UnityWebRequest req = UnityWebRequest.Post(apiUrl, JsonUtility.ToJson(ping), "application/json"))
        {
            req.timeout = 120;
            yield return req.SendWebRequest();
        }
    }

    // Update listens for keyboard-only radio controls (T to open, Enter to send, Tab to close).
    private void Update()
    {
        if (Time.timeScale == 0f) return; // Don't allow radio input while the game is paused (Time.timeScale = 0)
        if (Keyboard.current == null) return;

        // Press T to open the radio when closed (ignored while typing since chat is already open).
        if (!IsChatOpen && Keyboard.current.tKey.wasPressedThisFrame)
        {
            OpenChat();
            return;
        }

        if (IsChatOpen)
        {
            // Press Enter (or Numpad Enter) to transmit the typed message.
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
            {
                SubmitMessage();
            }
            // Press Tab to close the radio and return control to the player.
            else if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                CloseChat();
            }
        }
    }

    // ---------------------------------------------------------------------------------------
    // MISSION & OPERATOR CONFIGURATION (Called by Start Screen / Level Triggers)
    // ---------------------------------------------------------------------------------------
    // Updates the operator's name from the Start Screen input (defaults to "Ops" if blank).
    public void SetOperatorName(string customName)
    {
        npcName = string.IsNullOrWhiteSpace(customName) ? "Ops" : customName.Trim(); // If the input is blank, use "Ops" as the default name
        npcInstructions = npcInstructions.Replace("You are Ops,", "You are " + npcName + ","); // Update the system prompt to reflect the new operator name
        if (npcNameText != null)
        {
            npcNameText.text = "RADIO · CHANNEL 7 // " + npcName.ToUpper();
        }
    }

    // Updates the operator's alignment based on whether the player told the truth or lied about the earthquake risk.
    // Alignment in this context, refers to the operator's stance or loyalty, either towards the player (truth-teller) or the company (liar). This choice affects how the operator responds in future interactions.
    public void SetOperatorAlignment(bool toldTruth)
    {
        PlayerPrefs.SetInt(AlignmentKey, toldTruth ? 1 : 0); // Store the player's choice in PlayerPrefs for persistence across sessions.
        PlayerPrefs.Save();
        ApplyAlignmentToPrompt(toldTruth); // Update the system prompt to reflect the operator's alignment based on the player's choice.
    }

    // Appends a note to the system prompt to reflect the player's choice about telling the operator the truth or lying.
    private void ApplyAlignmentToPrompt(bool toldTruth)
    {
        if (toldTruth)
        {
            npcInstructions += " IMPORTANT UPDATE: The diver just showed you the director's private log proving the company knew about the earthquake risk. You no longer trust the company—become protective of the diver and urge them to prioritize saving survivors like Dr. Okafor over company data.";
        }
        else
        {
            npcInstructions += " IMPORTANT UPDATE: The diver kept the director's log secret. You remain loyal to the company and strongly push the diver to secure and upload the research data at all costs.";
        }
    }

    // Swaps the system prompt and offline manual hint when progressing to Level 2 or reading logs,
    // while preserving the existing conversation history.
    public void UpdateMissionContext(string newInstructions, string newFallbackHint)
    {
        npcInstructions = newInstructions;
        offlineFallbackHint = newFallbackHint;
    }

    public void AppendMissionContext(string extraInstructions, string extraFallbackHint)
    {
        if (!string.IsNullOrWhiteSpace(extraInstructions))
        {
            npcInstructions += " " + extraInstructions.Trim();
        }
        if (!string.IsNullOrWhiteSpace(extraFallbackHint))
        {
            offlineFallbackHint += "\n" + extraFallbackHint.Trim();
        }
    } 

    // ---------------------------------------------------------------------------------------
    // RADIO PANEL ACTIONS (Keyboard-Driven)
    // ---------------------------------------------------------------------------------------
    // Called when pressing T: show the radio panel, pause player movement, and focus input.
    public void OpenChat()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayRadioOpen();
        chatPanel.SetActive(true);
        if (playerController != null) playerController.enabled = false;
        StartCoroutine(FocusInputNextFrame());
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        playerInput.Select();
        playerInput.ActivateInputField();

        
    }

    // Waits one frame for ChatPanel to enable so TMP_InputField reliably captures typing.
    private IEnumerator FocusInputNextFrame()
    {
        yield return null;
        if (playerInput != null)
        {
            playerInput.text = ""; // Clears any stray 't' character from opening the radio
            playerInput.Select();
            playerInput.ActivateInputField();
        }
    }

    // Called when pressing Tab: hide the panel and restore player movement. History is kept.
    public void CloseChat()
    {
        if (playerInput != null) playerInput.DeactivateInputField();
        chatPanel.SetActive(false);
        if (playerController != null) playerController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Automatically forgets the conversation and resets the transcript on New Game or Game Over.
    public void ResetRadioMemory()
    {
        StopAllCoroutines();
        isWaitingForReply = false;

        history.Clear();
        transcriptText.text = "<color=" + operatorColor + "><b>" + npcName + ":</b> Channel 7 open. Describe what you see down there.</color>";
        statusText.text = "[ENTER] Transmit   |   [TAB] Close Radio";
        if (playerInput != null) playerInput.text = "";
    }

    // Called when pressing Enter: check the input, show it in the transcript, then ask Ollama.
    public void SubmitMessage()
    {
        if (isWaitingForReply) return; // one request at a time

        string playerMessage = playerInput.text.Trim();
        if (string.IsNullOrEmpty(playerMessage))
        {
            // Blank input: show a hint, keep input focused, and send nothing.
            statusText.text = "Type a message first, then press [ENTER].";
            playerInput.ActivateInputField();
            return;
        }

        playerInput.text = "";
        AddToTranscript("You", playerMessage);

        // Checks if the player's message describes any glyph shapes and updates the AI's lock/unlock rule before sending the request to Ollama.
        // Ultimately, this allows the AI to respond with the correct blast door sequence based on the player's correct description of the glyphs.
        GlyphSequenceRandomizer.RegisterPlayerChatDescription(playerMessage);

        // Checks if the player has reported the current gauge readings to the operator and updates the AI's knowledge of the gauges before sending the request to Ollama.
        ValvePuzzle.RegisterPlayerGaugeReport(playerMessage);

        // A coroutine can wait for the web request without freezing the game.
        StartCoroutine(RequestReply(playerMessage));
    }

    // ---------------------------------------------------------------------------------------
    // SENDING THE CHAT TO OLLAMA
    // ---------------------------------------------------------------------------------------
    private IEnumerator RequestReply(string playerMessage)
    {
        // 1. Lock submissions and show that the operator is responding.
        isWaitingForReply = true;
        statusText.text = "Transmitting to " + npcName + "...";

        // 2. Build the message list: system prompt first, then the earlier turns, then the new message.
        // The model needs earlier turns included in every request. · Eballou
        List<ChatMessage> messages = new List<ChatMessage>
        {
            new ChatMessage("system", npcInstructions) // your NPC prompt is sent here every time
        };
        messages.AddRange(history);
        messages.Add(new ChatMessage("user", playerMessage));

        // 3. Package everything as the request body and convert it to JSON text.
        OllamaChatRequest payload = new OllamaChatRequest
        {
            model = modelName,
            messages = messages,
            stream = false // Return one complete JSON object. · Eballou
        };
        string json = JsonUtility.ToJson(payload);

        // 4. Send an HTTP POST to Ollama and wait (up to 20 seconds) for the answer.
        using (UnityWebRequest request = UnityWebRequest.Post(apiUrl, json, "application/json"))
        {
            request.timeout = 180;
            yield return request.SendWebRequest(); // the coroutine pauses here until Ollama answers

            if (request.result != UnityWebRequest.Result.Success)
            {
                // 5a. Connection failed (Ollama not running, wrong URL or model name, timeout).
                // Log details to the Console and display the offline manual backup so play continues.
                Debug.LogWarning("Ollama request failed: " + request.error +
                    " | HTTP " + request.responseCode +
                    " | " + request.downloadHandler.text);

                AddToTranscript("System", "Signal interference — loading cached manual backup.");
                AddToTranscript(npcName, offlineFallbackHint);
                statusText.text = "Offline Backup Active   |   [TAB] Close";
            }
            else
            {
                // 5b. Success: read the JSON reply and pull out the operator's text.
                try
                {
                    OllamaChatResponse response =
                        JsonUtility.FromJson<OllamaChatResponse>(request.downloadHandler.text);
                    string reply = response != null && response.message != null
                        ? response.message.content
                        : null;

                    if (string.IsNullOrWhiteSpace(reply))
                    {
                        AddToTranscript(npcName, offlineFallbackHint);
                        statusText.text = "Backup used   |   [TAB] Close";
                    }
                    else
                    {
                        // 6. Save both sides of this exchange to memory, then show the reply.
                        if (SoundManager.Instance != null) SoundManager.Instance.PlayRadioReply();
                        history.Add(new ChatMessage("user", playerMessage));
                        history.Add(new ChatMessage("assistant", reply));
                        AddToTranscript(npcName, reply);
                        statusText.text = "[ENTER] Transmit   |   [TAB] Close Radio";
                    }
                }
                catch (Exception ex)
                {
                    // The response was not the JSON we expected; fall back to cached manual hint.
                    Debug.LogError("Could not parse Ollama response: " + ex.Message);
                    AddToTranscript(npcName, offlineFallbackHint);
                    statusText.text = "Parse fallback used   |   [TAB] Close";
                }
            }
        }

        // 7. Whatever happened, unlock submissions and refocus the input box for follow-ups.
        isWaitingForReply = false;
        playerInput.ActivateInputField();
    }

    // ---------------------------------------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------------------------------------
    // Add one line ("Speaker: text") to the transcript and scroll to the newest message.
    private void AddToTranscript(string speaker, string content)
    {
        // Player lines are gray, system messages red, operator lines green.
        string color = speaker == "You" ? playerColor
                     : speaker == "System" ? "#FF4637"
                     : operatorColor;

        // <noparse> shows the message exactly as typed, so tags typed by the player aren't applied.
        string safeContent = content.Replace("</noparse>", "");

        transcriptText.text += "\n\n<color=" + color + "><b>" + speaker + ":</b> <noparse>" + safeContent + "</noparse></color>";
        if (transcriptScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            transcriptScroll.verticalNormalizedPosition = 0f; // 0 = bottom of the scroll view
        }
    }
}