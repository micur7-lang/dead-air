using System.Collections;
using UnityEngine;

// Controls the physical movement of the Level 1 Blast Door once the correct
// 4-glyph sequence has been entered on the keypad.
public class BlastDoorController : MonoBehaviour
{
    [Header("Door Panels (Assign Left/Right)")]
    [SerializeField] private Transform leftDoorPanel;
    [SerializeField] private Transform rightDoorPanel;

    [Header("Slide Settings")]
    [SerializeField] private Vector3 leftOpenOffset = new Vector3(0f, -1.8f, 0f); // The local position offset applied when the left door panel is opened.
    [SerializeField] private Vector3 rightOpenOffset = new Vector3(0f, 1.8f, 0f); // The local position offset applied when the right door panel is opened.
    [SerializeField] private float slideDuration = 2.0f; // The time it takes for the door panels to slide open.

    private bool isOpen = false;
    private Vector3 leftClosedPos;
    private Vector3 rightClosedPos;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start() // Gets the starting closed local positions of the door panels when the scene loads.
    {
        if (leftDoorPanel != null) leftClosedPos = leftDoorPanel.localPosition;
        if (rightDoorPanel != null) rightClosedPos = rightDoorPanel.localPosition;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // Opens the door if the door is not already open. This method is called when the correct glyph sequence is entered.
    public void UnlockAndOpenDoor()
    {
        if (isOpen) return;
        isOpen = true;
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayDoorOpen(); // Play the door opening sound effect.
        StartCoroutine(SlideDoorOpenRoutine());
    }

    // Smoothly interpolates the door panel(s) from their closed position to their open offset.
    private IEnumerator SlideDoorOpenRoutine()
    {
        float elapsed = 0f;
        Vector3 leftTarget = leftClosedPos + leftOpenOffset;
        Vector3 rightTarget = rightClosedPos + rightOpenOffset;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / slideDuration);

            if (leftDoorPanel != null)
                leftDoorPanel.localPosition = Vector3.Lerp(leftClosedPos, leftTarget, t);

            if (rightDoorPanel != null)
                rightDoorPanel.localPosition = Vector3.Lerp(rightClosedPos, rightTarget, t);

            yield return null;
        }
    }
}