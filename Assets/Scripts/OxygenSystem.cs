
using UnityEngine;
using TMPro;

public class OxygenSystem : MonoBehaviour
{
    [Header("Oxygen Settings")]
    public float maxOxygen = 100f;
    public float oxygenLossPerSecond = 15f; // How much oxygen is lost per second when the timer is running.

    [Header("Oxygen HUD")]
    public TextMeshProUGUI oxygenText;

    private float currentOxygen;
    // Oxygen starts when the player enters the flooded area.
    private bool oxygenRunning = false;

    void Start()
    {
        // Give the player full oxygen when the level starts.
        currentOxygen = maxOxygen;

        // Show the starting oxygen amount on the screen.
        UpdateOxygenText();
    }

    void Update()
    {
        // Only decrease oxygen while the timer is running.
        if (!oxygenRunning)
            return;

        // Slowly decrease oxygen based on time.
        currentOxygen -= oxygenLossPerSecond * Time.deltaTime;

        // Make sure oxygen never goes below zero.
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        // Update the oxygen percentage on the HUD.
        UpdateOxygenText();

        // Check if the player has run out of oxygen.
        if (currentOxygen <= 0f)
        {
            oxygenRunning = false;
            Debug.Log("Player ran out of oxygen!");

            // We will add checkpoint respawning here later.
        }
    }

    void UpdateOxygenText()
    {
        // Show the remaining oxygen as a whole percentage.
        if (oxygenText != null)
        {
            oxygenText.text = "OXYGEN: " +
                Mathf.CeilToInt(currentOxygen) + "%";

            // Turn the text red when oxygen is getting low.
            if (currentOxygen <= 25f)
                oxygenText.color = Color.red;
            else
                oxygenText.color = Color.white;
        }
    }

    // We will use this when the player makes a valve mistake.
    public void ReduceOxygen(float amount)
    {
        currentOxygen -= Mathf.Max(0f, amount);
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        UpdateOxygenText();

        if (currentOxygen <= 0f)
            oxygenRunning = false;
    }

    // We can pause the oxygen timer when using the rebreather.
    public void PauseOxygen()
    {
        oxygenRunning = false;
    }

    // Start decreasing oxygen again.
    public void ResumeOxygen()
    {
        if (currentOxygen > 0f)
            oxygenRunning = true;
    }
}
