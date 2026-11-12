// OllamaNPCChat.cs - Lab 5.1
// Sends the player's messages to a language model running in Ollama on this computer,
// then shows the model's reply as NPC dialogue. Attach this script to AIChatManager.
using System; // Serializable, Exception
using System.Collections; // IEnumerator (needed for coroutines)
using System.Collections.Generic; // List<T>
using TMPro; // TextMeshPro text and input fields
using UnityEngine;
using UnityEngine.Networking; // UnityWebRequest (HTTP requests)
using UnityEngine.UI; // Button, ScrollRect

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
    // The name shown in front of the NPC's replies in the transcript.
    [SerializeField] private string npcName = "Nova";

    // =======================================================================================
    // NPC PROMPT - the text below is only a SAMPLE prompt (Nova). Leave it as it is.
    // npcInstructions is the system prompt: it sets the NPC's name, role, setting, personality,
    // speaking style, and limits. When you attach this script (step 18), Unity copies the
    // sample into the Inspector field "Npc Instructions", and the game uses the Inspector value.
    //
    // >>> WRITE YOUR OWN PROMPT IN THE INSPECTOR (step 21) <<<
    // Select AIChatManager and replace the text in "Npc Instructions" and "Npc Name".
    // Editing the sample below after attaching will NOT change your NPC.
    // =======================================================================================
    [TextArea(3, 6)]
    [SerializeField] private string npcInstructions =
        "You are Nova, a friendly guide on a mysterious space station. " +
        "Stay in character, respond naturally, and keep replies under 75 words. " +
        "Never claim to perform an in-game action that the game has not implemented.";

    // UI references. Drag the matching Hierarchy objects into these fields (step 19).
    [Header("Conversation Interface")]
    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TMP_Text transcriptText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button sendButton;
    [SerializeField] private Button clearButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private ScrollRect transcriptScroll; // Optional · Eballou

    // ---------------------------------------------------------------------------------------
    // CONVERSATION STATE
    // ---------------------------------------------------------------------------------------
    // Memory: every successful player message and NPC reply, in order. The model itself
    // remembers nothing between requests, so this list is resent every time.
    private readonly List<ChatMessage> history = new List<ChatMessage>();
    // True while waiting for Ollama, so the player cannot send twice or clear mid-request.
    private bool isWaitingForReply;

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
    // Awake runs once when the scene loads. Connect the panel buttons to their methods here,
    // so you do not add On Click entries for Send, Clear, or Close in the Inspector.
    private void Awake()
    {
        sendButton.onClick.AddListener(SubmitMessage);
        clearButton.onClick.AddListener(ClearConversation);
        closeButton.onClick.AddListener(CloseChat);
    }

    // Start runs once after Awake: reset the transcript and hide the chat panel.
    private void Start()
    {
        transcriptText.richText = false; // Show player input as text · Eballou
        ClearConversation();
        chatPanel.SetActive(false);
    }

    // Disconnect the buttons when this object is destroyed (good cleanup habit).
    private void OnDestroy()
    {
        if (sendButton != null) sendButton.onClick.RemoveListener(SubmitMessage);
        if (clearButton != null) clearButton.onClick.RemoveListener(ClearConversation);
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseChat);
    }

    // ---------------------------------------------------------------------------------------
    // BUTTON ACTIONS
    // ---------------------------------------------------------------------------------------
    // Called by TalkButton's On Click (step 20): show the panel and put the cursor in the input.
    public void OpenChat()
    {
        chatPanel.SetActive(true);
        playerInput.Select();
        playerInput.ActivateInputField();
    }

    // Close button: hide the panel. The conversation history is kept.
    public void CloseChat()
    {
        chatPanel.SetActive(false);
    }

    // Clear button: forget the conversation and reset the transcript.
    public void ClearConversation()
    {
        if (isWaitingForReply) return; // do not clear while a reply is on its way

        history.Clear();
        transcriptText.text = "Conversation ready. Ask the character a question.";
        statusText.text = "Ready";
        if (playerInput != null) playerInput.text = "";
    }

    // Send button: check the input, show it in the transcript, then ask Ollama for a reply.
    public void SubmitMessage()
    {
        if (isWaitingForReply) return; // one request at a time

        string playerMessage = playerInput.text.Trim();
        if (string.IsNullOrEmpty(playerMessage))
        {
            // Blank input: show a hint and send nothing.
            statusText.text = "Enter a message before sending.";
            return;
        }

        playerInput.text = "";
        AddToTranscript("You", playerMessage);

        // A coroutine can wait for the web request without freezing the game.
        StartCoroutine(RequestReply(playerMessage));
    }

    // ---------------------------------------------------------------------------------------
    // SENDING THE CHAT TO OLLAMA
    // ---------------------------------------------------------------------------------------
    private IEnumerator RequestReply(string playerMessage)
    {
        // 1. Lock the buttons and show that the NPC is "thinking".
        isWaitingForReply = true;
        sendButton.interactable = false;
        clearButton.interactable = false;
        statusText.text = "Waiting for " + npcName + "...";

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

        // 4. Send an HTTP POST to Ollama and wait (up to 180 seconds) for the answer.
        using (UnityWebRequest request = UnityWebRequest.Post(apiUrl, json, "application/json"))
        {
            request.timeout = 180;
            yield return request.SendWebRequest(); // the coroutine pauses here until Ollama answers

            if (request.result != UnityWebRequest.Result.Success)
            {
                // 5a. Connection failed (Ollama not running, wrong URL or model name, timeout).
                // Details go to the Console; the player sees a short message and can try again.
                Debug.LogError("Ollama request failed: " + request.error +
                    " | HTTP " + request.responseCode +
                    " | " + request.downloadHandler.text);

                AddToTranscript("System", "Message not delivered. Check Ollama and retry.");
                statusText.text = "Connection error · see Console";
            }
            else
            {
                // 5b. Success: read the JSON reply and pull out the NPC's text.
                try
                {
                    OllamaChatResponse response =
                        JsonUtility.FromJson<OllamaChatResponse>(request.downloadHandler.text);
                    string reply = response != null && response.message != null
                        ? response.message.content
                        : null;

                    if (string.IsNullOrWhiteSpace(reply))
                    {
                        AddToTranscript("System", "Ollama returned an empty response.");
                        statusText.text = "Response error";
                    }
                    else
                    {
                        // 6. Save both sides of this exchange to memory, then show the reply.
                        history.Add(new ChatMessage("user", playerMessage));
                        history.Add(new ChatMessage("assistant", reply));
                        AddToTranscript(npcName, reply);
                        statusText.text = "Ready";
                    }
                }
                catch (Exception ex)
                {
                    // The response was not the JSON we expected.
                    Debug.LogError("Could not parse Ollama response: " + ex.Message);
                    AddToTranscript("System", "Unable to read the model response.");
                    statusText.text = "Response error · see Console";
                }
            }
        }

        // 7. Whatever happened, unlock the buttons so the player can continue.
        isWaitingForReply = false;
        sendButton.interactable = true;
        clearButton.interactable = true;
    }

    // ---------------------------------------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------------------------------------
    // Add one line ("Speaker: text") to the transcript and scroll to the newest message.
    private void AddToTranscript(string speaker, string content)
    {
        transcriptText.text += "\n\n" + speaker + ": " + content;
        if (transcriptScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            transcriptScroll.verticalNormalizedPosition = 0f; // 0 = bottom of the scroll view
        }
    }
}