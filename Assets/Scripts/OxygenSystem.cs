using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class OxygenSystem : MonoBehaviour
{
    [Header("Oxygen Settings")]
    public float maxOxygen = 100f;
    public float generalOxygenLossPerSecond = 0.35f; // How much oxygen is lost per second in general.
    public float corridorLossPerSecond = 15f; // How much oxygen is lost per second while in the corridor.

    [Header("Oxygen HUD")]
    public TextMeshProUGUI oxygenText;

    [Header("Game Over UI (Optional — Auto-Reloads Level if Empty)")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI gameOverTitleText;
    public TextMeshProUGUI gameOverBodyText;
    public FirstPersonController playerController;

    private float currentOxygen;
    // Oxygen starts when the player enters the flooded area.
    private bool inFloodedCorridor = false;
    private bool puzzleCompleted = false; // Set to true when the player completes the puzzle, which stops oxygen from draining.
    private bool isDead = false; // The player is dead when oxygen reaches 0, which disables the player controller and shows the Game Over panel.
    private bool rebreatherActive = false; // True while the rebreather is on: oxygen does not drain.

    public bool IsOutOfOxygen => currentOxygen <= 0f || isDead; // Returns true if the player is out of oxygen, which can be used by other scripts to check the player's status.

    void Start()
    {
        // Give the player full oxygen when the level starts.
        currentOxygen = maxOxygen;

        if (playerController == null)
            playerController = FindFirstObjectByType<FirstPersonController>();
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Show the starting oxygen amount on the screen.
        UpdateOxygenText();
    }

    void Update()
    {
        // Only decrease oxygen while the timer is running and the rebreather is off (only in the main room, not the corridor).
        if (isDead || puzzleCompleted)
            return;

        if (LevelIntro.IsPlaying) return; // Don't allow the player to lose oxygen during the level intro sequence.
        
        // Determine the active oxygen drain rate based on the player's location and rebreather status.
        float activeDrainRate = 0f;
        if (inFloodedCorridor) // If the player is in the flooded corridor, oxygen drains faster no matter what.
            activeDrainRate = corridorLossPerSecond;
        else if (!rebreatherActive) // If the player is not in the corridor and the rebreather is off, oxygen drains at the general rate.
            activeDrainRate = generalOxygenLossPerSecond;

        if (activeDrainRate <= 0f)
            return; // No oxygen drain if the rate is zero or negative.

        // Slowly decrease oxygen based on time.
        currentOxygen -= activeDrainRate * Time.deltaTime;

        // Make sure oxygen never goes below zero.
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        // Update the oxygen percentage on the HUD.
        UpdateOxygenText();

        // Check if the player has run out of oxygen.
        if (currentOxygen <= 0f)
        {
            TriggerOxygenGameOver(); // Call the method to handle the game over state when oxygen is depleted.
        }
    }

    void UpdateOxygenText()
    {
        if (puzzleCompleted)
            return; // Don't update the oxygen text if the puzzle is completed, as oxygen is no longer relevant.

        // Show the remaining oxygen as a whole percentage.
        if (oxygenText != null)
        {
            oxygenText.text = "OXYGEN: " +
                Mathf.CeilToInt(currentOxygen) + "%";

            // Turn the text red when oxygen is getting low.
            if (currentOxygen <= 25f)
                oxygenText.color = Color.red;
            else if (rebreatherActive)
                oxygenText.color = Color.cyan; // Show cyan color when the rebreather is active.
            else
                oxygenText.color = Color.white;

        }
    }

    // We will use this when the player makes a valve mistake.
    public void ReduceOxygen(float amount)
    {
        if (isDead || puzzleCompleted) return; // Prevents further oxygen reduction if the player is already dead or the puzzle is completed.

        currentOxygen -= Mathf.Max(0f, amount);
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        UpdateOxygenText();

        if (currentOxygen <= 0f) // Check if oxygen has reached zero after the reduction.
            TriggerOxygenGameOver();
    }

    private void TriggerOxygenGameOver()
    {
        if (isDead) return;
        isDead = true;
        inFloodedCorridor = false;

        if (playerController != null) // Disable the player controller to prevent further movement or actions.
            playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None; // Unlocks the cursor so the player can interact with the UI.
        Cursor.visible = true;

        if (gameOverPanel != null) // Shows the game over panel.
        {
            if (gameOverTitleText != null)
                gameOverTitleText.text = "OXYGEN DEPLETED — MISSION FAILED";
            if (gameOverBodyText != null)
                gameOverBodyText.text = "Suit reserves reached 0% on the Lower Deck. Click below to retry the descent.";
            gameOverPanel.SetActive(true);
        }
        else
        {
            StartCoroutine(AutoRetryLevel());
        }
    }

    private IEnumerator AutoRetryLevel() // Automatically reloads the current level if the Game over Panel isn't assigned
    {
        if (oxygenText != null)
            oxygenText.text = "OXYGEN: 0% — SUIT FAILURE (RETRYING...)";

        yield return new WaitForSeconds(2.5f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void RetryCurrentLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // We can pause the oxygen timer when using the rebreather.
    public void PauseOxygen()
    {
        inFloodedCorridor = false;
    }

    // Start decreasing oxygen again.
    public void ResumeOxygen()
    {
        if (currentOxygen > 0f && !puzzleCompleted && !isDead)
            inFloodedCorridor = true;
    }

    // Called by the Rebreather to switch the oxygen drain off and back on,
    // even while the player is standing in the flooded corridor.
    public void SetRebreather(bool active)
    {
        rebreatherActive = active;
        UpdateOxygenText(); // Update the oxygen text to reflect the rebreather status (cyan color when active).
    }

    public void CompletePuzzle()
    {
        puzzleCompleted = true;
        inFloodedCorridor = false; // Stop oxygen drain when the puzzle is completed.
        rebreatherActive = false; // Ensure the rebreather is considered inactive when the puzzle is completed.
        
        if (oxygenText != null)
            oxygenText.text = "OXYGEN: STABILIZED (" + Mathf.CeilToInt(currentOxygen) + "%)";
            oxygenText.color = Color.green; // Change the oxygen text color to green to indicate success.
    }
}