using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))] // The CharacterController component attached to the player is required for this script to work
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement & Look")]
    public float moveSpeed = 5f; // How fast the player will be able to move
    public float mouseSensitivity = 0.5f; // How sensitive the mouse will be when looking around
    public Transform cameraTransform; // The transform of the camera that will be used for looking around

    private CharacterController controller; // The CharacterController component attached to the player
    private float verticalRotation = 0f; // The current vertical rotation of the camera, used to clamp the camera's rotation so it doesn't flip upside down
    private float verticalVelocity = 0f; // How fast the player will be able to jump

    private void Awake() // Awake is called immediately when the script is loaded
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform; // If no camera transform is assigned, it uses the main camera's transform
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f); // Set the game's master volume to the saved value
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 0.5f); // Set the game's mouse sensitivity to the saved value
        Cursor.lockState = CursorLockMode.Locked; // Locks the cursor to the center of the screen, so it doesn't move around while looking
        Cursor.visible = false; // Makes the cursor invisible while the game is running
    }

    // Update is called once per frame
    private void Update()
    {
        HandleLook(); //Starts looking for mouse inputs every frame
        HandleMove(); //Starts looking for keyboard inputs every frame
    }

    private void HandleLook() // Handles the player's looking around based on mouse input
    {
        if (Mouse.current == null || cameraTransform == null) return; // If there is no mouse or camera transform, it returns early to avoid errors

        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity; // Controls how quickly the player can look around with the mouse (sensitivity)

        transform.Rotate(Vector3.up * mouseDelta.x); // Allows the player to rotate based on the mouse's X-axis movement (left and right)

        verticalRotation -= mouseDelta.y; //Rotation clamps
        verticalRotation = Mathf.Clamp(verticalRotation, -85f, 85f);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f); //Allows the player to look up and down, while still having the camera's rotation clamped, so it doesn't flip upside down 
    }

    private void HandleMove() // Handles the player's movement based on keyboard input
    {
        if (Keyboard.current == null) return; // If there is no keyboard, it returns early to avoid errors

        float x = 0f;
        float z = 0f;
        // w, a, s, d keys for movement
        if (Keyboard.current.aKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed) x += 1f;
        if (Keyboard.current.wKey.isPressed) z += 1f;
        if (Keyboard.current.sKey.isPressed) z -= 1f;

        Vector3 move = (transform.right * x + transform.forward * z).normalized;

        if (controller.isGrounded && verticalVelocity < 0) //Keeps the player on the ground, if they aren't jumping
            verticalVelocity = -2f;
        verticalVelocity += Physics.gravity.y * Time.deltaTime; // Applies gravity to the player, so they fall when they aren't on the ground

        Vector3 finalMove = move * moveSpeed + Vector3.up * verticalVelocity; // Combines the player's movement and vertical velocity into a single vector, so they can move and fall at the same time
        controller.Move(finalMove * Time.deltaTime);
    }
}