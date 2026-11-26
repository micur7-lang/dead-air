using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// IntroSequence.cs
// Plays after CONNECT on the main menu: a black screen where the story lines type out,
// then the radio operator (using the name the player chose) introduces itself.
// SPACE skips the typing; SPACE again loads Level 1.
// Put this on an empty "IntroManager" object in the MainMenu scene.
public class IntroSequence : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject introPanel;    // full-screen black panel
    [SerializeField] private TMP_Text introText;       // where the lines type out
    [SerializeField] private TMP_Text continueText;    // "[ Press SPACE to begin ]"

    [Header("Lines ({NAME} is replaced with the AI's name)")]
    [TextArea(1, 3)]
    [SerializeField]
    private string[] stationLines =
    {
        "STATION 84 · 300 METERS BELOW THE SURFACE",
        "Seismic event detected. All decks sealed. Life support failing."
    };

    [TextArea(1, 3)]
    [SerializeField]
    private string[] radioLines =
    {
        "...Diver? Diver, do you copy? This is {NAME} on the Meridian.",
        "The station cameras are down. I can't see anything down there. You'll have to be my eyes.",
        "I've got every manual for this station. Describe what you see, and I'll tell you what it means.",
        "I'm just a <b>T</b> away. Press <b>T</b> anytime to talk to me."
    };

    [Header("Colors")]
    [SerializeField] private string stationColor = "#9AA8AD"; // gray
    [SerializeField] private string radioColor = "#6EFFBE";   // radio green

    [Header("Timing (slow and eerie)")]
    [SerializeField] private float secondsPerCharacter = 0.07f;   // slow typing
    [SerializeField] private float punctuationPause = 0.35f;      // extra hold after . , ? ! and ...
    [SerializeField] private float pauseBetweenLines = 1.6f;      // silence between lines
    [SerializeField] private float pauseBeforeRadio = 2.5f;       // longer silence before the radio first speaks

    [Header("Sound (optional)")]
    [SerializeField] private AudioSource radioStatic;   // plays when the radio lines start
    [SerializeField] private AudioSource typeSound;     // short tick/blip played for each typed letter
    [Range(0f, 0.3f)]
    [SerializeField] private float typePitchVariation = 0.08f;  // small random pitch change so the ticks feel less mechanical

    private string sceneToLoad;
    private string fullText;
    private bool skipRequested;
    private bool finished;
    private bool loading;
    private float startTime;

    private void Awake()
    {
        if (introPanel != null) introPanel.SetActive(false);
    }

    // Called by MainMenu after the player presses CONNECT.
    public void Play(string aiName, string levelScene)
    {
        sceneToLoad = levelScene;
        startTime = Time.unscaledTime;
        skipRequested = false;
        finished = false;

        introPanel.SetActive(true);
        if (continueText != null) continueText.gameObject.SetActive(false);

        StartCoroutine(PlayRoutine(aiName));
    }

    private IEnumerator PlayRoutine(string aiName)
    {
        // <noparse> keeps any symbols in the player's chosen name from being read as formatting.
        string safeName = "<noparse>" + aiName.Replace("</noparse>", "") + "</noparse>";

        // Build every line with its color.
        var lines = new List<string>();
        foreach (string line in stationLines)
            lines.Add("<color=" + stationColor + ">" + line + "</color>");
        foreach (string line in radioLines)
            lines.Add("<color=" + radioColor + "><b>" + safeName + ":</b> " + line.Replace("{NAME}", safeName) + "</color>");

        // The finished text, used if the player skips.
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
            sb.Append(Separator(i)).Append(lines[i]);
        fullText = sb.ToString();

        introText.text = "";
        introText.maxVisibleCharacters = 0;
        int shown = 0;

        for (int i = 0; i < lines.Count && !skipRequested; i++)
        {
            if (i == stationLines.Length)
            {
                // Long silence, then the radio crackles in.
                yield return WaitOrSkip(pauseBeforeRadio);
                if (skipRequested) break;
                if (radioStatic != null) radioStatic.Play();
            }

            // Add the next line, then reveal it one character at a time.
            introText.text += Separator(i) + lines[i];
            introText.ForceMeshUpdate();
            int total = introText.textInfo.characterCount;

            while (shown < total && !skipRequested)
            {
                shown++;
                introText.maxVisibleCharacters = shown;

                char c = introText.textInfo.characterInfo[shown - 1].character;
                if (!char.IsWhiteSpace(c)) PlayTypeSound();

                float wait = secondsPerCharacter;
                if (c == '.' || c == ',' || c == '?' || c == '!') wait += punctuationPause;
                yield return WaitOrSkip(wait);
            }

            if (!skipRequested)
                yield return WaitOrSkip(pauseBetweenLines);
        }

        // Show everything (covers skipping too).
        introText.text = fullText;
        introText.maxVisibleCharacters = 99999;

        finished = true;
        if (continueText != null) continueText.gameObject.SetActive(true);
    }

    // Waits, but stops early if the player presses SPACE to skip.
    private IEnumerator WaitOrSkip(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end && !skipRequested)
            yield return null;
    }

    private void PlayTypeSound()
    {
        if (typeSound == null || typeSound.clip == null) return;
        typeSound.pitch = 1f + Random.Range(-typePitchVariation, typePitchVariation);
        typeSound.PlayOneShot(typeSound.clip);
    }

    // Blank line between lines, and a bigger gap before the radio starts.
    private string Separator(int lineIndex)
    {
        if (lineIndex == 0) return "";
        if (lineIndex == stationLines.Length) return "\n\n\n";
        return "\n\n";
    }

    private void Update()
    {
        if (introPanel == null || !introPanel.activeSelf || loading) return;

        // Gently blink the "Press SPACE" line once everything is shown.
        if (finished && continueText != null)
            continueText.alpha = 0.4f + 0.6f * Mathf.PingPong(Time.unscaledTime, 1f);

        // Ignore keys for a moment so the CONNECT press doesn't skip the intro.
        if (Time.unscaledTime - startTime < 0.3f) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (!finished) skipRequested = true;
            else LoadLevel();
        }
    }

    private void LoadLevel()
    {
        loading = true;
        SceneManager.LoadScene(sceneToLoad);
    }
}