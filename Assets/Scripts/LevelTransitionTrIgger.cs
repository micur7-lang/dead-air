using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelTransitionTrigger : MonoBehaviour
{
    [Header("Level 1 Narrative Choice UI")]
    public GameObject logChoicePanel;
    public TextMeshProUGUI tellButtonText;
    public FirstPersonController playerController;

    [Header("Transition Settings")]
    public string nextSceneName = "Level2_LowerDeck";
    public float transitionDelay = 2.5f;

    [Header("Optional Transition UI")]
    [TextArea] public string arrivalMessage = "AIRLOCK SEALED\nDESCENDING TO LEVEL 2: LOWER DECK...";

    private bool triggered = false;
    private bool choiceMade = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<FirstPersonController>();
        if (logChoicePanel != null)
            logChoicePanel.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other) // Checks if the player has entered the trigger zone and initiates the transition sequence if so.
    {
        if (triggered) return;

        if (other.CompareTag("Player") || other.GetComponent<FirstPersonController>() != null)
        {
            triggered = true;
            if (logChoicePanel != null)
            {
                // Pauses movement while the player makes the Level 1 choice
                if (playerController != null) playerController.enabled = false;

                if (tellButtonText != null)
                {
                    // Update the button text to include the operator's name from PlayerPrefs
                    string opName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops").ToUpper();
                    tellButtonText.text = "TELL " + opName;
                }

                Cursor.lockState = CursorLockMode.None; // Unlocks the cursor so the player can interact with the UI.
                Cursor.visible = true;
                logChoicePanel.SetActive(true);
            }
            else
            {
                StartCoroutine(TransitionRoutine()); // Starts the transition to the next scene if no choice UI is wired up.
            }
        }
    }

    public void ChooseTellOperator()
    {
        FinalizeChoiceAndTransition(true);
    }

    public void ChooseKeepSecret()
    {
        FinalizeChoiceAndTransition(false);
    }

    private void FinalizeChoiceAndTransition(bool toldTruth) // Called when the player makes a choice regarding the Director's Log. It updates the AI's alignment, hides the choice panel, and re-enables player control.
    {
        if (choiceMade) return;
        choiceMade = true;

        // Saves alignment so Level 2's OllamaNPCChat loads the updated personality
        PlayerPrefs.SetInt(OllamaNPCChat.AlignmentKey, toldTruth ? 1 : 0);
        PlayerPrefs.Save();

        if (logChoicePanel != null)
            logChoicePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked; // Re-locks the cursor again for gameplay.
        Cursor.visible = false;

        StartCoroutine(TransitionRoutine()); // Starts the transition to the next scene after the choice is made.
    }

    private IEnumerator TransitionRoutine() // Handles the next scene loading.
    {

        float elapsed = 0f;
        while (elapsed < transitionDelay)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}
