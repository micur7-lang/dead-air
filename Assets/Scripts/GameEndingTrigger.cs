using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameEndingTrigger : MonoBehaviour
{
    [Header("Narrative Choice UI")] // The UI panel that presents the player with the two narrative choices.
    public GameObject choicePanel;
    public FirstPersonController playerController;

    [Header("Ending UI")]
    public GameObject endingPanel;
    public CanvasGroup endingCanvasGroup;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingBodyText;

    [Header("Ending A — Ending: Survivors (Save Dr. Okafor)")] // The title and body text for Ending A, which is triggered when the player chooses to save Dr. Okafor.
    public string endingATitle = "ENDING: SURVIVORS";
    [TextArea(3, 6)]
    public string endingABody =
        "Last power cell routed to the ascent pod. Dr. Okafor makes it back to the surface alive—the station's research goes down with the hull.\n\n" +
        "{OP} // CH-07: \"Pod confirmed on sonar. Okafor is coming home. You made the human call, diver. Meridian out.\"";


    [Header("Ending B — Ending: Payload (Upload the Data)")] // The title and body text for Ending B, which is triggered when the player chooses to upload the data.
    public string endingBTitle = "ENDING: PAYLOAD";
    [TextArea(3, 6)]
    public string endingBBody =
        "Last power cell routed to the surface uplink. The earthquake telemetry reaches Meridian intact—Dr. Okafor never makes the ascent.\n\n" +
        "{OP} // CH-07: \"Transmission complete... we have everything. God help us explain the rest. Meridian out.\"";

    [Header("Flow")] // The duration of the fade-in effect for the ending panel and text.
    public float fadeDuration = 2.0f;
    public string mainMenuSceneName = "MainMenu";
    public OxygenSystem oxygenSystem;

    [Header("Ending Audio")]
    public AudioSource endingAudioSource;
    public AudioSource levelMusicToStop; // The audio source that plays the level 2 music, which will be stopped when the ending sequence begins.
    public AudioClip endingAMusic; // The audio clip that will be played for Ending A.
    public AudioClip endingBMusic; // The audio clip that will be played for Ending B

    private bool triggered = false;
    private bool choiceMade = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        if (oxygenSystem == null)
            oxygenSystem = FindFirstObjectByType<OxygenSystem>(); // Attempt to find the OxygenSystem in the scene if not assigned in the Inspector.
        if (playerController == null)
            playerController = FindFirstObjectByType<FirstPersonController>(); // Attempt to find the FirstPersonController in the scene if not assigned in the Inspector.
        if (choicePanel != null)
            choicePanel.SetActive(false); // Ensure the choice panel is hidden at the start of the game.
    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnTriggerEnter(Collider other) // Checks if the player has entered the trigger zone and initiates the ending sequence if so.
    {
        // If the ending sequence has already been triggered or if the player is out of oxygen, do not trigger the ending sequence again.
        if (triggered) return;
        if (oxygenSystem != null && oxygenSystem.IsOutOfOxygen) return;

        if (triggered) return; // Prevents the ending sequence from being triggered multiple times.

        if (other.CompareTag("Player") || other.GetComponent<FirstPersonController>() != null) // Checks if the object entering the trigger zone is the player or has a FirstPersonController component.
        {
            triggered = true;

            if (oxygenSystem != null)
                oxygenSystem.enabled = false; // Disables the oxygen system to prevent further oxygen depletion during the ending sequence.

            if (playerController != null)
                playerController.enabled = false;

            Cursor.lockState = CursorLockMode.None; // Unlocks the cursor so the player can interact with the UI.
            Cursor.visible = true;

            if (choicePanel != null)
                choicePanel.SetActive(true);
            else
                ChooseSealBreach(); // Fallback if no choice UI is wired up
        }
    }

    public void ChooseSealBreach()
    {
        if (choiceMade) return; // Prevents the player from making multiple choices.
        choiceMade = true;
        if (choicePanel != null) choicePanel.SetActive(false); // Hides the choice panel after a choice is made.
        PlayEndingMusic(endingAMusic);
        StartCoroutine(EndingSequence(endingATitle, FormatOperatorName(endingABody)));
    }

    public void ChooseDivertPower()
    {
        if (choiceMade) return; // Prevents the player from making multiple choices.
        choiceMade = true;
        if (choicePanel != null) choicePanel.SetActive(false); // Hides the choice panel after a choice is made.
        PlayEndingMusic(endingBMusic);
        StartCoroutine(EndingSequence(endingBTitle, FormatOperatorName(endingBBody)));
    }

    private void PlayEndingMusic(AudioClip clip) // Plays the specified ending music clip and stops the level 2 music if it is playing.
    {
        if (levelMusicToStop != null)
            levelMusicToStop.Stop(); // Stops the level 2 music if it is currently playing.

        if (endingAudioSource != null && clip != null)
        {
            endingAudioSource.clip = clip; // Sets the audio source's clip to the specified ending music.
            endingAudioSource.loop = false; // Ensures the ending music does not loop.
            endingAudioSource.Play(); // Plays the ending music.
        }
    }

    private string FormatOperatorName(string rawText) // Replaces the placeholder {OP} in the ending text with the operator's name stored in PlayerPrefs.
    {
        string opName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops").ToUpper();
        return rawText.Replace("{OP}", opName);
    }

    private IEnumerator EndingSequence(string finalTitle, string finalBody)
    {
        if (endingTitleText != null) endingTitleText.text = finalTitle; // Sets the title text of the ending panel to the final title based on the player's choice.
        if (endingBodyText != null) endingBodyText.text = finalBody; // Sets the body text of the ending panel to the final body based on the player's choice.

        if (endingPanel != null)
        {
            if (endingCanvasGroup != null) endingCanvasGroup.alpha = 0f;
            endingPanel.SetActive(true);
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            if (endingCanvasGroup != null)
                endingCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        if (endingCanvasGroup != null)
            endingCanvasGroup.alpha = 1f;
    }

    // Lets the player step away from the final choice (for example to go find a missing code).
    // Closes the choice, gives control back, and lets the trigger fire again when the player walks back in.
    public void ReturnToExploring()
    {
        if (choiceMade) return;

        triggered = false;
        if (choicePanel != null) choicePanel.SetActive(false);
        if (oxygenSystem != null) oxygenSystem.enabled = true;
        if (playerController != null) playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}