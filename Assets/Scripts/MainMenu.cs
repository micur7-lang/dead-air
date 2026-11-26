using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "Level1_UpperDeck";

    [Header("Name the AI (shown after pressing START)")]
    [SerializeField] private GameObject buttonGroup;    // the main menu buttons
    [SerializeField] private GameObject namePanel;      // the INCOMING SIGNAL panel
    [SerializeField] private TMP_InputField nameInput;  // where the player types the AI's name
    [SerializeField] private TMP_Text nameErrorText;    // red text for "give them a name" (optional)

    [Header("Intro (plays after CONNECT, then loads Level 1)")]
    [SerializeField] private IntroSequence introSequence;

    [Header("Radio Screen (display only)")]
    [SerializeField] private TMP_InputField operatorNameInput; // the name field on the radio in the background

    public const string OperatorNameKey = "OperatorName"; // read by Level 1 to name the radio operator
    private const int MaxNameLength = 12;

    private bool isLoading;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        string saved = PlayerPrefs.GetString(OperatorNameKey, "");

        // The radio in the background only shows the name now; the player types it in the name panel.
        if (operatorNameInput != null)
        {
            operatorNameInput.interactable = false;
            operatorNameInput.text = saved;
        }

        if (nameInput != null)
        {
            nameInput.characterLimit = MaxNameLength;
            nameInput.text = saved;                              // pre-fill the last name used
            nameInput.onValueChanged.AddListener(OnNameTyped);   // copy the name onto the radio as you type
            nameInput.onSubmit.AddListener(_ => StartGame());    // pressing Enter works like CONNECT
        }

        if (namePanel != null) namePanel.SetActive(false);
        ClearError();
    }

    // START button: hide the menu buttons and show the name panel.
    public void OpenNamePanel()
    {
        if (buttonGroup != null) buttonGroup.SetActive(false);
        if (namePanel != null) namePanel.SetActive(true);
        ClearError();

        if (nameInput != null)
        {
            nameInput.Select();
            nameInput.ActivateInputField();
        }
    }

    // BACK button on the name panel: return to the main menu buttons.
    public void CloseNamePanel()
    {
        if (namePanel != null) namePanel.SetActive(false);
        if (buttonGroup != null) buttonGroup.SetActive(true);
    }

    // CONNECT button: save the name, play the intro, then load Level 1.
    public void StartGame()
    {
        if (isLoading) return;

        string chosenName = nameInput != null ? nameInput.text.Trim() : "";

        if (string.IsNullOrEmpty(chosenName))
        {
            if (nameErrorText != null) nameErrorText.text = "The radio is waiting. Give them a name.";
            if (nameInput != null) nameInput.ActivateInputField();
            return;
        }

        isLoading = true;
        PlayerPrefs.SetString(OperatorNameKey, chosenName);
        PlayerPrefs.DeleteKey(OllamaNPCChat.AlignmentKey); // Clear any previous alignment choice so the player can make a new choice every playthrough.
        PlayerPrefs.Save();

        // Play the radio intro first if it's set up; otherwise go straight to Level 1.
        if (introSequence != null)
        {
            if (namePanel != null) namePanel.SetActive(false);
            introSequence.Play(chosenName, firstLevelScene);
        }
        else
        {
            SceneManager.LoadScene(firstLevelScene);
        }
    }

    private void OnNameTyped(string typed)
    {
        if (operatorNameInput != null) operatorNameInput.text = typed;
        ClearError();
    }

    private void ClearError()
    {
        if (nameErrorText != null) nameErrorText.text = "";
    }
}