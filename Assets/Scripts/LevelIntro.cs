using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// LevelIntro.cs
// Plays a short black-screen "entering the level" sequence when a level starts:
// station lines type out slowly, then the radio operator (using the player's chosen name) speaks.
// The player can't move until it finishes. SPACE skips the typing; SPACE again starts the level.
// It only plays the first time the level loads, so restarting after running out of oxygen skips it.
// Put this on an empty "LevelIntroManager" object in the level scene.
public class LevelIntro : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject introPanel;    // full-screen black panel
    [SerializeField] private TMP_Text introText;       // where the lines type out
    [SerializeField] private TMP_Text continueText;    // "[ Press SPACE to continue ]"

    [Header("Lines ({NAME} is replaced with the AI's name)")]
    [TextArea(1, 3)]
    [SerializeField]
    private string[] stationLines =
    {
        "UPPER DECK CLEARED",
        "Descending to the Lower Deck...",
        "STATION 84 � LOWER DECK � FLOODING IN PROGRESS"
    };

    [TextArea(1, 3)]
    [SerializeField]
    private string[] radioLines =
    {
        "The lift held. Barely. You're on the Lower Deck now.",
        "Sensors say this whole level is taking on water. Watch your oxygen.",
        "The pumps are your way through. Find the valves and read me the gauges.",
        "And diver... somewhere down there, Dr. Okafor is still alive."
    };

    [Header("Colors")]
    [SerializeField] private string stationColor = "#9AA8AD"; // gray
    [SerializeField] private string radioColor = "#6EFFBE";   // radio green

    [Header("Timing (slow and eerie)")]
    [SerializeField] private float secondsPerCharacter = 0.07f;
    [SerializeField] private float punctuationPause = 0.35f;
    [SerializeField] private float pauseBetweenLines = 1.6f;
    [SerializeField] private float pauseBeforeRadio = 2.5f;

    [Header("Sound (optional)")]
    [SerializeField] private AudioSource radioStatic;
    [SerializeField] private AudioSource typeSound;
    [Range(0f, 0.3f)]
    [SerializeField] private float typePitchVariation = 0.08f;

    [Header("Player (found automatically if empty)")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private OllamaNPCChat radioChat;
    [SerializeField] private PlayerInteractor playerInteractor;

    // Levels whose intro already played this session (so a retry doesn't replay it).
    private static readonly HashSet<string> playedLevels = new HashSet<string>();

    // Call this when a brand-new game starts (from the main menu) so intros play again.
    public static void ResetPlayed() => playedLevels.Clear();

    // True while the intro is playing, false after it ends. Other scripts can check this to know if the player is frozen.
    public static bool IsPlaying { get; private set; } = false;

    private bool skipRequested;
    private bool finished;
    private bool done;
    private float startTime;

    private void Start()
    {
        if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
        if (radioChat == null) radioChat = FindFirstObjectByType<OllamaNPCChat>();
        if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        string levelName = SceneManager.GetActiveScene().name;
        if (playedLevels.Contains(levelName))
        {
            if (introPanel != null) introPanel.SetActive(false);
            done = true;
            return;
        }
        playedLevels.Add(levelName);

        SetPlayerFrozen(true);
        IsPlaying = true;
        introPanel.SetActive(true);
        if (continueText != null) continueText.gameObject.SetActive(false);
        startTime = Time.unscaledTime;

        string aiName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops");
        StartCoroutine(PlayRoutine(aiName));
    }

    private IEnumerator PlayRoutine(string aiName)
    {
        string safeName = "<noparse>" + aiName.Replace("</noparse>", "") + "</noparse>";

        var lines = new List<string>();
        foreach (string line in stationLines)
            lines.Add("<color=" + stationColor + ">" + line + "</color>");
        foreach (string line in radioLines)
            lines.Add("<color=" + radioColor + "><b>" + safeName + ":</b> " + line.Replace("{NAME}", safeName) + "</color>");

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
            sb.Append(Separator(i)).Append(lines[i]);
        string fullText = sb.ToString();

        introText.text = "";
        introText.maxVisibleCharacters = 0;
        int shown = 0;

        for (int i = 0; i < lines.Count && !skipRequested; i++)
        {
            if (i == stationLines.Length)
            {
                yield return WaitOrSkip(pauseBeforeRadio);
                if (skipRequested) break;
                if (radioStatic != null) radioStatic.Play();
            }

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

        introText.text = fullText;
        introText.maxVisibleCharacters = 99999;

        finished = true;
        if (continueText != null) continueText.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (done) return;

        if (finished && continueText != null)
            continueText.alpha = 0.4f + 0.6f * Mathf.PingPong(Time.unscaledTime, 1f);

        // Ignore keys for a moment so a key held from the loading screen doesn't skip it.
        if (Time.unscaledTime - startTime < 0.3f) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (!finished) skipRequested = true;
            else EndIntro();
        }
    }

    private void EndIntro()
    {
        done = true;
        introPanel.SetActive(false);
        IsPlaying = false;
        SetPlayerFrozen(false);
    }

    // Stops movement, looking around, [E] interactions and the radio while the intro plays.
    private void SetPlayerFrozen(bool frozen)
    {
        if (playerController != null) playerController.enabled = !frozen;
        if (playerInteractor != null) playerInteractor.enabled = !frozen;
        if (radioChat != null) radioChat.enabled = !frozen;
    }

    private string Separator(int lineIndex)
    {
        if (lineIndex == 0) return "";
        if (lineIndex == stationLines.Length) return "\n\n\n";
        return "\n\n";
    }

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
}