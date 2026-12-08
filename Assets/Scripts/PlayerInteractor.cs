using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Raycast Settings")]
    [SerializeField] private Transform cameraTransform; // The player's camera transform (used to cast a "ray" forward from the player's view)
    [SerializeField] private float interactDistance = 3.5f; // The maximum distance at which the player can interact with objects
    [SerializeField] private LayerMask interactLayer = ~0; // Everything by default

    [Header("HUD & Radio Reference")]
    [SerializeField] private TMP_Text interactionPromptText; // The on-screen "[E]" prompt text that appears when looking at an interactable object
    [SerializeField] private OllamaNPCChat radioChat; // Reference to the radio chat system, used to pause world interaction while typing on the radio
    [SerializeField] private GameObject inspectPanel; // Shared clue/note inspection panel so [E] closes it from anywhere
    [SerializeField] private GameObject documentPanel;  // Level 2 NotebookSystem DocumentPanel

    private IInteractable currentTarget;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        if (cameraTransform == null && Camera.main != null) // Finds the Main Camera automatically if left unassigned.
            cameraTransform = Camera.main.transform;

        if (interactionPromptText != null)  // Clears the HUD Interaction Prompt when starting the game.
            interactionPromptText.text = "";
    }
    
    // Update is called once per frame
    private void Update()
    {
        // Pause world interaction while typing on the radio/AI chat or in a keypad UI
        if (radioChat != null && radioChat.IsChatOpen)
        {
            ClearPrompt();
            return;
        }

        // If a glyph/note inspection panel is currently open, pressing [E] closes it regardless of where the player is aiming (fix)
        if (inspectPanel != null && inspectPanel.activeSelf)
        {
            ClearPrompt();
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                inspectPanel.SetActive(false);
            }
            return;
        }

        // Close Level 2 DocumentPanel with [E] from anywhere (fix)
        if (documentPanel != null && documentPanel.activeSelf)
        {
            ClearPrompt();
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                documentPanel.SetActive(false);
            }
            return;
        }

        CheckForInteractable(); // Checks for interactbles every frame and updates the on-screen prompt text accordingly.  

        if (currentTarget != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentTarget.Interact(); // Calls the Interact() method on the currently targeted interactable object when the player presses [E].
        }
    }

    private void CheckForInteractable() // Casts a ray forward from the player's camera to check for interactable objects and updates the on-screen prompt text accordingly.
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayer))
        {
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                currentTarget = interactable;
                if (interactionPromptText != null)
                    interactionPromptText.text = "[E] " + interactable.GetPromptText();
                return;
            }
        }

        ClearPrompt();
    }

    private void ClearPrompt() // Clears the current target and the on-screen prompt text when the player is not looking at an interactable object.
    {
        currentTarget = null;
        if (interactionPromptText != null)
            interactionPromptText.text = "";
    }
}