using TMPro;
using UnityEngine;

// FinalCodeEntry.cs
// Sits between the final choice and the ending.
// The choice buttons call SelectSaveDoctor() / SelectUploadData() instead of the ending directly.
// A code panel asks for that system's code; the correct code plays the ending
// (through GameEndingTrigger), a wrong one shows ACCESS DENIED.
// Put this on the same object as GameEndingTrigger (or any object in Level 2).
public class FinalCodeEntry : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameEndingTrigger gameEnding;   // found automatically if empty
    [SerializeField] private GameObject choicePanel;         // the SAVE DR. OKAFOR / UPLOAD THE DATA panel

    [Header("Code panel")]
    [SerializeField] private GameObject codePanel;
    [SerializeField] private TMP_Text codeTitleText;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private TMP_Text feedbackText;          // ACCESS DENIED etc.
    [SerializeField] private TMP_Text notebookHintText;      // shows the saved code if the player saved it

    [Header("Code ids (must match the CodeFile ids)")]
    [SerializeField] private string doctorCodeId = "MEDICAL";
    [SerializeField] private string dataCodeId = "RESEARCH";

    private string pendingId;
    private bool pendingDoctor;

    private void Start()
    {
        if (gameEnding == null) gameEnding = FindFirstObjectByType<GameEndingTrigger>();
        if (codePanel != null) codePanel.SetActive(false);

        if (codeInput != null)
        {
            codeInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            codeInput.characterLimit = 4;
            codeInput.onSubmit.AddListener(_ => SubmitCode()); // Enter submits
        }
    }

    // Hook the SAVE DR. OKAFOR button to this.
    public void SelectSaveDoctor() => OpenCodePanel(true);

    // Hook the UPLOAD THE DATA button to this.
    public void SelectUploadData() => OpenCodePanel(false);

    private void OpenCodePanel(bool doctor)
    {
        pendingDoctor = doctor;
        pendingId = doctor ? doctorCodeId : dataCodeId;

        if (choicePanel != null) choicePanel.SetActive(false);
        if (codePanel != null) codePanel.SetActive(true);

        if (codeTitleText != null)
            codeTitleText.text = doctor
                ? "LAB DOOR · ENTER MEDICAL OVERRIDE CODE"
                : "DATA CORE · ENTER RESEARCH UPLINK CODE";

        if (feedbackText != null) feedbackText.text = "";
        UpdateNotebookHint();

        if (codeInput != null)
        {
            codeInput.text = "";
            codeInput.Select();
            codeInput.ActivateInputField();
        }
    }

    private void UpdateNotebookHint()
    {
        if (notebookHintText == null) return;

        NotebookSystem notebook = NotebookSystem.Instance;
        if (notebook != null && notebook.IsSaved(pendingId))
            notebookHintText.text = "NOTEBOOK:  " + notebook.GetLabel(pendingId).ToUpper() + "   " + notebook.GetCode(pendingId);
        else
            notebookHintText.text = "Your notebook has no entry for this code.";
    }

    // Hook the CONFIRM button to this (Enter also works).
    public void SubmitCode()
    {
        if (codePanel == null || !codePanel.activeSelf) return;

        string correct = NotebookSystem.Instance != null ? NotebookSystem.Instance.GetCode(pendingId) : null;
        string typed = codeInput != null ? codeInput.text.Trim() : "";

        if (correct == null)
        {
            // No file with this code exists in the scene: don't lock the player out.
            Debug.LogWarning("FinalCodeEntry: no code registered for " + pendingId + ", letting the choice through.");
        }
        else if (typed != correct)
        {
            if (feedbackText != null) feedbackText.text = "ACCESS DENIED · INVALID CODE";
            if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleError();
            if (codeInput != null)
            {
                codeInput.text = "";
                codeInput.ActivateInputField();
            }
            return;
        }

        // Correct: play the ending.
        codePanel.SetActive(false);
        if (gameEnding == null) return;

        if (pendingDoctor) gameEnding.ChooseSealBreach();   // Ending: Survivors
        else gameEnding.ChooseDivertPower();                 // Ending: Payload
    }

    // Hook a LEAVE button to this: closes the panels and lets the player go find the code.
    // Walking back into the Final Chamber opens the choice again.
    public void LeaveToSearch()
    {
        if (codePanel != null) codePanel.SetActive(false);
        if (gameEnding != null) gameEnding.ReturnToExploring();
        if (HudMessage.Instance != null)
            HudMessage.Instance.Show("FIND THE CODE, THEN RETURN TO THE FINAL CHAMBER");
    }

    // Hook the BACK button to this: returns to the two choices.
    public void Back()
    {
        if (codePanel != null) codePanel.SetActive(false);
        if (choicePanel != null) choicePanel.SetActive(true);
    }
}