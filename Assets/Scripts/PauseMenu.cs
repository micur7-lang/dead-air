using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Added to use the Slider class for volume and sensitivity controls

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public FirstPersonController playerController;
    public OllamaNPCChat aiChat;

    public Slider volumeSlider; // Reference to the volume slider in the pause menu
    public Slider sensitivitySlider; // Reference to the sensitivity slider in the pause menu
    public FirstPersonController firstPersonController; // Reference to the FirstPersonController script to adjust mouse sensitivity

    public static bool isPaused { get; private set; } = false; // Static property to check if the game is paused

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f); // Default volume is 1 (max)
        float savedSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 0.5f); // Default sensitivity is 0.5
        
        isPaused = false;
        Time.timeScale = 1f;

        if (playerController == null)
            playerController = FindFirstObjectByType<FirstPersonController>();
        if (aiChat == null)
            aiChat = FindFirstObjectByType<OllamaNPCChat>();
        if (pausePanel != null)
            pausePanel.SetActive(false);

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
    
    // Update is called once per frame
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P)) // Toggle pause menu when "P" key is pressed
        {
            if (aiChat != null && aiChat.IsChatOpen) return; // Do not allow pausing if the AI chat is open or when P is pressed

            if (isPaused) ResumeGame(); // Resume the game if it's currently paused
            else PauseGame(); // Pause the game if it's currently running
        }
    }

    public void PauseGame() // Pauses the game
    {
        if (Cursor.lockState == CursorLockMode.None && (aiChat == null || !aiChat.IsChatOpen)) // Only allow pausing if the cursor is not locked and the AI chat is not open
        {
            return; // Do not pause the game if the AI chat is open
        }

        isPaused = true;
        Time.timeScale = 0f; // Freezes the game time when paused

        if (volumeSlider != null) volumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f); // Update the volume slider to reflect the current volume setting
        if (sensitivitySlider != null) sensitivitySlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 0.5f); // Update the sensitivity slider to reflect the current sensitivity setting

        if (playerController != null) playerController.enabled = false; // Disable player controls when the game is paused
        if (pausePanel != null) pausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None; // Unlocks the cursor when the game is paused
        Cursor.visible = true;
    }

    public void ResumeGame() // Resumes the game
    {
        isPaused = false;
        Time.timeScale = 1f; // Resumes the game time when unpaused
        if (playerController != null) playerController.enabled = true; // Enable player controls when the game is resumed
        if (pausePanel != null) pausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked; // Locks the cursor when the game is resumed
        Cursor.visible = false;
    }

    public void QuitToMenu()
    {
        isPaused = false; // Reset the pause state before quitting to the main menu
        Time.timeScale = 1f; // Reset time scale to normal before quitting and loading the main menu scene
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Time.timeScale = 1f; // Reset time scale to normal before quitting the game
        Application.Quit(); // Quit the application (only works in a built game, not in the editor)

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Stop play mode in Unity Editor as well
        #endif
    }

    public void SetVolume(float volume) // Sets the game's master volume
    {
        AudioListener.volume = volume; // Adjusts the game's master volume based on the slider value
        PlayerPrefs.SetFloat("MasterVolume", volume); // Saves the new volume setting to PlayerPrefs
        PlayerPrefs.Save(); // Ensures the new volume setting is saved immediately
    }

    public void SetSensitivity(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", sensitivity); // Saves the new mouse sensitivity setting to PlayerPrefs
        PlayerPrefs.Save(); // Ensures the new sensitivity setting is saved immediately

        if (firstPersonController != null)
        {
            firstPersonController.mouseSensitivity = sensitivity; // Updates the mouse sensitivity in the FirstPersonController script
        }
    }
}