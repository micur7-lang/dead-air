using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameEndingTrigger : MonoBehaviour
{
    [Header("Ending UI")]
    public GameObject endingPanel;
    public CanvasGroup endingCanvasGroup;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingBodyText;

    [Header("Ending Copy")] // The text that will be displayed on the ending panel when the player reaches the end of level 2.
    public string titleMessage = "CHAMBER SEALED — DOCTOR RESCUED";
    [TextArea(3, 6)]
    public string bodyMessage =
        "Emergency bulkheads locked. Dr. Vance stabilized and prepped for ascent.\n\n" +
        "OPS // CH-07: \"Good work down there, diver. Extraction pod is inbound. Meridian out.\"";

    [Header("Flow")] // The duration of the fade-in effect for the ending panel and text.
    public float fadeDuration = 2.0f;
    public string mainMenuSceneName = "MainMenu";
    public OxygenSystem oxygenSystem;

    private bool triggered = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        if (oxygenSystem == null)
            oxygenSystem = FindFirstObjectByType<OxygenSystem>(); // Attempt to find the OxygenSystem in the scene if not assigned in the Inspector.
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other) // Checks if the player has entered the trigger zone and initiates the ending sequence if so.
    {
        if (triggered) return;

        if (other.CompareTag("Player") || other.GetComponent<FirstPersonController>() != null)
        {
            triggered = true;
            StartCoroutine(EndingSequence());
        }
    }

    private IEnumerator EndingSequence()
    {
        // Stop oxygen drain once the player reaches safety
        if (oxygenSystem != null)
            oxygenSystem.enabled = false;

        // Unlock cursor so the player can click Return to Menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (endingTitleText != null) endingTitleText.text = titleMessage;
        if (endingBodyText != null) endingBodyText.text = bodyMessage;

        if (endingPanel != null)
            endingPanel.SetActive(true);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            if (endingCanvasGroup != null)
                endingCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}