using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

    public Slider volumeSlider; // Reference to the volume slider in the main menu
    public Slider sensitivitySlider; // Reference to the sensitivity slider in the main menu

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        string saved = PlayerPrefs.GetString(OperatorNameKey, "");
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f); // Default volume is 1 (max)
        float savedSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 0.5f); // Default sensitivity is 0.5

        AudioListener.volume = savedVolume; // Set the game's master volume to the saved value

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

        if (volumeSlider != null)
        {
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.value = savedSensitivity;
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }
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
        LevelIntro.ResetPlayed(); // new game: level intros play again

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

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume; // Set the game's master volume to the slider value
        PlayerPrefs.SetFloat("MasterVolume", volume);
        PlayerPrefs.Save();
    }

    public void SetSensitivity(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", sensitivity);
        PlayerPrefs.Save();
    }

    public void QuitGame()
    {
        Application.Quit(); // Quit the application (only works in a built game, not in the editor)

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Stop play mode in Unity Editor as well
#endif
    }
}