using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// NotebookSystem.cs
// Put this on an empty "NotebookManager" object in Level 2.
// - Shows a document panel when the player opens a CodeFile with [E].
// - While a document is open, [N] saves its code to the notebook.
// - Otherwise, [N] opens/closes the notebook, which lists every saved code.
// - [Tab] closes the document and the notebook.
// It also remembers this playthrough's codes so the final code entry can check them.
public class NotebookSystem : MonoBehaviour
{
    public static NotebookSystem Instance { get; private set; }

    [Header("Document panel (shown when a file is opened)")]
    [SerializeField] private GameObject documentPanel;
    [SerializeField] private TMP_Text documentTitleText;
    [SerializeField] private TMP_Text documentBodyText;
    [SerializeField] private TMP_Text documentHintText;   // "[N] Save to notebook | [E] Close"

    [Header("Notebook panel ([N])")]
    [SerializeField] private GameObject notebookPanel;
    [SerializeField] private TMP_Text notebookBodyText;

    [Header("References (found automatically if empty)")]
    [SerializeField] private OllamaNPCChat radioChat;

    private readonly Dictionary<string, string> codes = new Dictionary<string, string>();  // id -> code
    private readonly Dictionary<string, string> labels = new Dictionary<string, string>(); // id -> "Medical Override"
    private readonly List<string> saved = new List<string>();                              // ids saved to the notebook

    private CodeFile openFile;

    public bool IsDocumentOpen => openFile != null;

    private void Awake()
    {
        Instance = this;
        if (documentPanel != null) documentPanel.SetActive(false);
        if (notebookPanel != null) notebookPanel.SetActive(false);
    }

    private void Start()
    {
        if (radioChat == null) radioChat = FindFirstObjectByType<OllamaNPCChat>();
    }

    // ---------- Codes ----------

    // Called by each CodeFile when the level starts.
    public void RegisterCode(string id, string label, string value)
    {
        codes[id] = value;
        labels[id] = label;
    }

    public string GetCode(string id) => codes.TryGetValue(id, out string value) ? value : null;
    public string GetLabel(string id) => labels.TryGetValue(id, out string label) ? label : id;
    public bool IsSaved(string id) => saved.Contains(id);

    // ---------- Document ----------

    // Called by CodeFile when the player presses [E] on it.
    public void ToggleDocument(CodeFile file)
    {
        if (openFile == file)
        {
            CloseDocument();
            return;
        }

        openFile = file;
        if (notebookPanel != null) notebookPanel.SetActive(false);
        if (documentTitleText != null) documentTitleText.text = file.Title;
        if (documentBodyText != null) documentBodyText.text = file.Body;
        UpdateDocumentHint();
        if (documentPanel != null) documentPanel.SetActive(true);
    }

    public void CloseDocument()
    {
        openFile = null;
        if (documentPanel != null) documentPanel.SetActive(false);
    }

    private void UpdateDocumentHint()
    {
        if (documentHintText == null || openFile == null) return;
        documentHintText.text = IsSaved(openFile.CodeId)
            ? "SAVED TO NOTEBOOK   |   [E] Close"
            : "[N] Save to notebook   |   [E] Close";
    }

    // ---------- Input ----------

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (radioChat != null && radioChat.IsChatOpen) return; // typing to the radio
        if (IsTypingInInputField()) return;                    // typing a code, etc.

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            CloseDocument();
            if (notebookPanel != null) notebookPanel.SetActive(false);
            return;
        }

        if (Keyboard.current.nKey.wasPressedThisFrame)
        {
            if (openFile != null) SaveOpenFile();
            else ToggleNotebook();
        }
    }

    private void SaveOpenFile()
    {
        string id = openFile.CodeId;
        if (!saved.Contains(id))
        {
            saved.Add(id);
            if (SoundManager.Instance != null) SoundManager.Instance.PlayItemPickup();
            if (HudMessage.Instance != null)
                HudMessage.Instance.Show("SAVED TO NOTEBOOK: " + GetLabel(id).ToUpper() + " CODE");
        }
        UpdateDocumentHint();
    }

    private void ToggleNotebook()
    {
        if (notebookPanel == null) return;

        bool show = !notebookPanel.activeSelf;
        if (show) RefreshNotebook();
        notebookPanel.SetActive(show);
    }

    private void RefreshNotebook()
    {
        if (notebookBodyText == null) return;

        if (saved.Count == 0)
        {
            notebookBodyText.text = "No entries yet.\n\nOpen a file with [E], then press [N] to save its code here.";
            return;
        }

        var sb = new StringBuilder();
        foreach (string id in saved)
            sb.Append(GetLabel(id).ToUpper()).Append("   ").Append(GetCode(id)).Append("\n");
        notebookBodyText.text = sb.ToString();
    }

    private static bool IsTypingInInputField()
    {
        if (EventSystem.current == null) return false;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null) return false;
        TMP_InputField field = selected.GetComponent<TMP_InputField>();
        return field != null && field.isFocused;
    }
}