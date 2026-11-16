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

    private ValvePuzzle puzzle;
    private int valveIndex;

    public string Letter => valveLetter;

    // Called by ValvePuzzle when the level starts.
    public void Setup(ValvePuzzle owner, int index)
    {
        puzzle = owner;
        valveIndex = index;
    }

    // Shown on screen as "[E] Turn Valve A".
    public string GetPromptText()
    {
        if (puzzle == null) return "Valve " + valveLetter;
        if (puzzle.IsSolved) return "Pumps running";
        if (puzzle.IsBusy) return "Turning...";
        return "Turn Valve " + valveLetter;
    }

    // Runs when the player presses [E] while looking at this valve.
    public void Interact()
    {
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