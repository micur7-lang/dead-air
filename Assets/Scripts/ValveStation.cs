using System.Collections;
using TMPro;
using UnityEngine;

// ValveStation.cs
// Put this on each valve parent object (Valve_A, Valve_B, Valve_C, Valve_D).
// Lets the player look at the valve and press [E] to turn it.
// The ValvePuzzle on the ValveWall decides what the turn actually does.
public class ValveStation : MonoBehaviour, IInteractable
{
    [Header("This Valve")]
    [SerializeField] private string valveLetter = "A";
    [SerializeField] private TMP_Text gaugeText;   // the number on the gauge (GaugeText)
    [SerializeField] private Transform wheel;      // the red wheel that spins (Wheel)

    [Header("Wheel Spin")]
    [SerializeField] private float spinDegrees = 360f;
    [SerializeField] private float spinTime = 0.6f;

    [Header("Inventory Requirement (Optional)")] // Allows one of the valves to be missing a handle. The player must have a "Valve Handle" in their inventory to turn this specific valve.
    [SerializeField] private bool requiresHandle = false;

    private ValvePuzzle puzzle;
    private int valveIndex;
    private bool handleAttached = false;

    public string Letter => valveLetter;

    // True while this valve still needs the handle attached before it can turn.
    public bool IsMissingHandle => requiresHandle && !handleAttached;

    // Called by ValvePuzzle when the level starts.
    public void Setup(ValvePuzzle owner, int index)
    {
        puzzle = owner;
        valveIndex = index;
    }

    // Called by ValvePuzzle at the start of the level to decide (at random) which valve is missing its handle.
    // Hides this valve's wheel if it needs the handle, shows it otherwise.
    public void SetRequiresHandle(bool needsHandle)
    {
        requiresHandle = needsHandle;
        handleAttached = false;
        if (wheel != null) wheel.gameObject.SetActive(!needsHandle);
    }

    // Shown on screen as "[E] Turn Valve A".
    public string GetPromptText()
    {
        if (puzzle == null) return "Valve " + valveLetter;
        if (puzzle.IsSolved) return "Pumps running";
        if (puzzle.IsBusy) return "Turning...";

        if (requiresHandle && !handleAttached) // If this valve requires a handle, and the player doesn't have one, show a different prompt.
        {
            PlayerInventory inv = FindFirstObjectByType<PlayerInventory>();
            return (inv != null && inv.HasItem("Valve Handle"))
                ? "Attach Valve Handle to Valve " + valveLetter
                : "Valve " + valveLetter + " (Missing Handle)";
        }

        return "Turn Valve " + valveLetter;
    }

    // Runs when the player presses [E] while looking at this valve. Also, if the valve requires a handle, this will attach it if the player has one in their inventory.
    public void Interact()
    {
        if (requiresHandle && !handleAttached)
        {
            PlayerInventory inv = FindFirstObjectByType<PlayerInventory>();
            if (inv != null && inv.ConsumeItem("Valve Handle")) // If the player has a handle, consume it and attach it to this valve.
            {
                handleAttached = true;
                if (wheel != null) wheel.gameObject.SetActive(true);

                HudMessage hud = FindFirstObjectByType<HudMessage>();
                if (hud != null) hud.Show("VALVE HANDLE ATTACHED TO VALVE " + valveLetter);

                if (puzzle != null) puzzle.RefreshRadio(); // let the radio operator know the handle is back on
            }
            else // If the player doesn't have a handle, show a message that the valve is missing its handle.
            {
                HudMessage hud = FindFirstObjectByType<HudMessage>();
                if (hud != null) hud.Show("VALVE " + valveLetter + " IS MISSING ITS HANDLE");
            }
            return;
        }

        if (puzzle != null)
            puzzle.TryTurnValve(valveIndex);
    }

    // Updates the number and color on this valve's gauge.
    public void SetReading(int pressure, Color color)
    {
        if (gaugeText == null) return;
        gaugeText.text = pressure.ToString();
        gaugeText.color = color;
    }

    // Spins the wheel one full turn around its own axis, then stops where it started.
    public IEnumerator SpinWheel()
    {
        if (wheel == null) yield break;

        Quaternion startRotation = wheel.localRotation;
        float elapsed = 0f;

        while (elapsed < spinTime)
        {
            elapsed += Time.deltaTime;
            float angle = Mathf.Lerp(0f, spinDegrees, elapsed / spinTime);
            wheel.localRotation = startRotation * Quaternion.AngleAxis(angle, Vector3.up);
            yield return null;
        }

        wheel.localRotation = startRotation;
    }
}