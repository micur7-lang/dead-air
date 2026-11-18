using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelTransitionTrigger : MonoBehaviour
{
    [Header("Transition Settings")]
    public string nextSceneName = "Level2_LowerDeck";
    public float transitionDelay = 2.5f;

    [Header("Optional Transition UI")]
    public CanvasGroup fadeCanvasGroup;
    public TextMeshProUGUI statusText;
    [TextArea] public string arrivalMessage = "AIRLOCK SEALED\nDESCENDING TO LEVEL 2: LOWER DECK...";

    private bool triggered = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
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
            StartCoroutine(TransitionRoutine());
        }
    }

    private IEnumerator TransitionRoutine() // Handles the next scene loading.
    {
        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = arrivalMessage;
        }

        float elapsed = 0f;
        while (elapsed < transitionDelay)
        {
            elapsed += Time.deltaTime;
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = Mathf.Clamp01(elapsed / (transitionDelay * 0.6f));
            }
            yield return null;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}
