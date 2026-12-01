using UnityEngine;

// CodeFile.cs
// A file/document lying somewhere in Level 2 that contains a 4-digit code.
// Press [E] to open it (the code is shown), [N] while it's open to save the code to the notebook.
// The code is random every playthrough.
// Put this on the file object (it needs a collider so [E] works).
public class CodeFile : MonoBehaviour, IInteractable
{
    [Header("Which code this is (the final code entry checks these ids)")]
    [SerializeField] private string codeId = "MEDICAL";            // MEDICAL or RESEARCH
    [SerializeField] private string codeLabel = "Medical Override"; // shown in the notebook

    [Header("What the document says ({CODE} is replaced with the code)")]
    [SerializeField] private string fileTitle = "MEDICAL BAY · EMERGENCY PROCEDURES";
    [TextArea(4, 10)]
    [SerializeField]
    private string fileBody =
        "If the lab door seals during an emergency, it can be opened with the medical override.\n\n" +
        "MEDICAL OVERRIDE CODE:  {CODE}\n\n" +
        "Authorized medical staff only. Do not share.";

    public string CodeId => codeId;
    public string CodeValue { get; private set; }
    public string Title => fileTitle;
    public string Body => fileBody.Replace("{CODE}", CodeValue);

    private void Start()
    {
        CodeValue = Random.Range(1000, 10000).ToString();

        if (NotebookSystem.Instance != null)
            NotebookSystem.Instance.RegisterCode(codeId, codeLabel, CodeValue);
        else
            Debug.LogWarning("CodeFile: no NotebookSystem in the scene.");

        Debug.Log("CodeFile: " + codeLabel + " code this run is " + CodeValue);
    }

    public string GetPromptText()
    {
        return "Read " + codeLabel + " File";
    }

    public void Interact()
    {
        if (NotebookSystem.Instance != null)
            NotebookSystem.Instance.ToggleDocument(this);
    }
}