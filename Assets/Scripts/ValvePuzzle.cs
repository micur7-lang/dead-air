using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

// ValvePuzzle.cs
// Put this on the ValveWall object in the Pump Room.
// Holds the four gauge pressures, checks the safety rules when a valve is turned,
// takes oxygen for mistakes, and keeps the radio AI updated with the pump manual
// and the live gauge readings (through OllamaNPCChat.UpdateMissionContext).
//
// How a turn works:
//   - The turned valve drops by pressureDrop.
//   - Some pressure is pushed into the valve to its right (A -> B -> C -> D). D vents outside.
//   - Breaking a safety rule = pressure surge: gauges reset to the start and the player loses oxygen.
//   - Solved when every gauge reads safeLevel or lower.
public class ValvePuzzle : MonoBehaviour
{
    [Header("Valves (in order: A, B, C, D)")]
    [SerializeField] private ValveStation[] valves = new ValveStation[4];

    [Header("Missing Handle")]
    [SerializeField] private bool randomizeMissingHandle = true; // pick a random valve to be missing its handle each playthrough

    [Header("Pressure Settings")]
    [SerializeField] private int[] startPressures = { 65, 50, 25, 70 };
    [SerializeField] private int pressureDrop = 40;
    [SerializeField] private int pressurePush = 10;
    [SerializeField] private int safeLevel = 25;
    [SerializeField] private int maxPressure = 100;

    [Header("Safety Rules (only the radio operator knows these)")]
    [SerializeField] private int burstLimit = 80;      // Rule 1: never turn a valve reading over this
    [SerializeField] private int bLimitForC = 40;      // Rule 2: never turn C while B reads over this
    [SerializeField] private int dLimitForA = 50;      // Rule 3: never turn A while D reads this or more

    [Header("Mistake Penalty")]
    [SerializeField] private OxygenSystem oxygenSystem;
    [SerializeField] private float oxygenPenalty = 10f;

    [Header("Gauge Colors")]
    [SerializeField] private Color normalColor = Color.black;
    [SerializeField] private Color dangerColor = new Color(0.8f, 0.05f, 0.05f);
    [SerializeField] private Color safeColor = new Color(0.05f, 0.5f, 0.2f);

    [Header("AI Radio")]
    [SerializeField] private OllamaNPCChat radioChat;
    [TextArea(5, 12)]
    [SerializeField]
    private string level2Instructions =
        "You are {NAME}, the radio operator aboard the ship Meridian on the ocean surface, talking to a repair diver " +
        "in the flooded Lower Deck of Station 84, 300m underwater after an earthquake. The diver is in the Pump Room. " +
        "You are urgent, brief and worried about the flooding. Speak in 1-2 short sentences under 45 words. " +
        "Stay in character and never claim to turn valves or open doors yourself.";

    [Header("Events (hook up doors, sounds, lights here)")]
    public UnityEvent onValveTurned;
    public UnityEvent onMistake;
    public UnityEvent onSolved;

    private int[] pressures = new int[4];
    private string lastEvent = "No valves turned yet.";

    public bool IsSolved { get; private set; }
    public bool IsBusy { get; private set; }

    private static readonly string[] Letters = { "A", "B", "C", "D" };
    private static ValvePuzzle activeInstance;

    private int missingHandleIndex = -1;
    private bool playerReportedGauges = false;

    private void Awake()
    {
        activeInstance = this;
        playerReportedGauges = false;
    }

    private void Start()
    {
        // Find the oxygen system and radio automatically if they were left empty.
        if (oxygenSystem == null) oxygenSystem = FindFirstObjectByType<OxygenSystem>();
        if (radioChat == null) radioChat = FindFirstObjectByType<OllamaNPCChat>();

        for (int i = 0; i < valves.Length; i++)
        {
            if (valves[i] != null) valves[i].Setup(this, i);
            else Debug.LogWarning("ValvePuzzle: valve slot " + i + " is empty.");
        }

        // Pick which valve is missing its handle this playthrough.
        if (randomizeMissingHandle)
        {
            missingHandleIndex = Random.Range(0, valves.Length);
            for (int i = 0; i < valves.Length; i++)
                if (valves[i] != null) valves[i].SetRequiresHandle(i == missingHandleIndex);

            Debug.Log("ValvePuzzle: valve " + Letters[missingHandleIndex] + " is missing its handle this run.");
        }
        else
        {
            for (int i = 0; i < valves.Length; i++)
                if (valves[i] != null && valves[i].IsMissingHandle) missingHandleIndex = i;
        }

        ResetPressures();
        UpdateGauges();
        UpdateRadio();
    }

// Called from OllamaNPCChat.SubmitMessage() when the player sends a message in chat.
    public static void RegisterPlayerGaugeReport(string playerMessage)
    {
        if (activeInstance == null || string.IsNullOrWhiteSpace(playerMessage)) return;

        // Require at least two separate numbers (e.g., "65, 50, 25, 70") so mentioning
        // "valve B" or "handle" alone does NOT unlock the gauge readings early.
        int numberCount = 0;
        bool inNumber = false;
        foreach (char c in playerMessage)
        {
            if (char.IsDigit(c))
            {
                if (!inNumber)
                {
                    numberCount++;
                    inNumber = true;
                }
            }
            else
            {
                inNumber = false;
            }
        }

        if (numberCount >= 2)
        {
            activeInstance.playerReportedGauges = true;
            activeInstance.UpdateRadio();
        }
    }

    // Called by ValveStation when the player presses [E] on a valve.
    public void TryTurnValve(int index)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayValveTurn();
        if (IsSolved || IsBusy) return;
        StartCoroutine(TurnRoutine(index));
    }

    private IEnumerator TurnRoutine(int index)
    {
        IsBusy = true;

        // Check the rules using the readings from BEFORE the turn.
        string brokenRule = GetBrokenRule(pressures, index);

        if (valves[index] != null)
            yield return StartCoroutine(valves[index].SpinWheel());

        if (brokenRule != null)
        {
            Mistake(index, brokenRule);
        }
        else
        {
            pressures = Turn(pressures, index);
            onValveTurned.Invoke();

            if (IsGoal(pressures))
            {
                Solve();
            }
            else if (FindSolution(pressures) == null)
            {
                // The safe turns led to a dead end, so the system surges and resets (no oxygen lost).
                ResetPressures();
                lastEvent = "Valve " + Letters[index] + " turned safely, but pressure backed up and the system surged. " +
                            "All gauges reset to their starting readings.";
                Debug.Log("ValvePuzzle: dead end reached, gauges reset.");
            }
            else
            {
                lastEvent = "Valve " + Letters[index] + " turned safely.";
            }
        }

        UpdateGauges();
        UpdateRadio();
        IsBusy = false;
    }

    private void Mistake(int index, string brokenRule)
    {
        if (oxygenSystem != null) oxygenSystem.ReduceOxygen(oxygenPenalty);

        ResetPressures();
        if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleError();
        lastEvent = "MISTAKE: the diver turned valve " + Letters[index] + " (" + brokenRule + "). " +
                    "Pressure surged, all gauges reset, and the diver lost oxygen.";

        Debug.Log("ValvePuzzle: wrong valve " + Letters[index] + " - " + brokenRule);
        onMistake.Invoke();
    }

    private void Solve()
    {
        IsSolved = true;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayPuzzleSolved();
        if (oxygenSystem != null) oxygenSystem.CompletePuzzle();
        lastEvent = "SOLVED: all gauges are safe. The pumps are running and the corridor is draining.";
        Debug.Log("ValvePuzzle: solved!");
        onSolved.Invoke();
    }

    private void ResetPressures()
    {
        for (int i = 0; i < 4; i++)
            pressures[i] = startPressures[i];
    }

    // ---------- Rules ----------

    // Returns which rule is broken by turning this valve, or null if the turn is safe.
    private string GetBrokenRule(int[] state, int index)
    {
        if (state[index] > burstLimit)
            return "it read over " + burstLimit + " and burst";
        if (index == 2 && state[1] > bLimitForC)
            return "C was turned while B read over " + bLimitForC;
        if (index == 0 && state[3] >= dLimitForA)
            return "A was turned while D read " + dLimitForA + " or more";
        return null;
    }

    private string GetSafeReason(int[] state, int valveIndex)
    {
        switch (valveIndex)
        {
            case 0:
                return "D is " + state[3] + " (below " + dLimitForA + ") and A is " + state[0] + " (" + burstLimit + " or under)";
            case 1:
                return "B is " + state[1] + " (" + burstLimit + " or under) and has no inter-valve lock";
            case 2:
                return "B is " + state[1] + " (" + bLimitForC + " or under) and C is " + state[2] + " (" + burstLimit + " or under)";
            case 3:
                return "D is " + state[3] + " (at or under the " + burstLimit + " burst limit) and venting D lowers it below " + dLimitForA + " so A becomes safe";
            default:
                return "all pressure limits are clear";
        }
    }

    private int[] Turn(int[] state, int index)
    {
        int[] next = (int[])state.Clone();
        next[index] = Mathf.Max(0, next[index] - pressureDrop);
        if (index < 3)
            next[index + 1] = Mathf.Min(maxPressure, next[index + 1] + pressurePush);
        return next;
    }

    private bool IsGoal(int[] state)
    {
        foreach (int p in state)
            if (p > safeLevel) return false;
        return true;
    }

    // Searches every safe sequence of turns and returns the shortest one that wins,
    // or null if winning is impossible from here. The state space is tiny, so this is instant.
    private List<int> FindSolution(int[] start)
    {
        var queue = new Queue<int[]>();
        var cameFrom = new Dictionary<int, (int parentKey, int valve)>();
        int startKey = Key(start);

        queue.Enqueue(start);
        cameFrom[startKey] = (-1, -1);

        while (queue.Count > 0)
        {
            int[] state = queue.Dequeue();
            int key = Key(state);

            if (IsGoal(state))
            {
                var path = new List<int>();
                while (cameFrom[key].parentKey != -1)
                {
                    path.Insert(0, cameFrom[key].valve);
                    key = cameFrom[key].parentKey;
                }
                return path;
            }

            for (int v = 0; v < 4; v++)
            {
                if (GetBrokenRule(state, v) != null) continue;
                int[] next = Turn(state, v);
                int nextKey = Key(next);
                if (cameFrom.ContainsKey(nextKey)) continue;
                cameFrom[nextKey] = (key, v);
                queue.Enqueue(next);
            }
        }
        return null;
    }

    private static int Key(int[] s)
    {
        return ((s[0] * 101 + s[1]) * 101 + s[2]) * 101 + s[3];
    }

    // ---------- Gauges ----------

    private void UpdateGauges()
    {
        for (int i = 0; i < valves.Length; i++)
        {
            if (valves[i] == null) continue;

            Color color = normalColor;
            if (pressures[i] > burstLimit) color = dangerColor;
            else if (pressures[i] <= safeLevel) color = safeColor;

            valves[i].SetReading(pressures[i], color);
        }
    }

    // ---------- AI Radio ----------

    // Called by ValveStation when the missing handle gets attached.
    public void RefreshRadio()
    {
        UpdateRadio();
    }

    // True if one valve still needs its handle attached.
    private bool HandleStillMissing()
    {
        return missingHandleIndex >= 0 && valves[missingHandleIndex] != null && valves[missingHandleIndex].IsMissingHandle;
    }

    // Sends the pump manual, live readings and the safest next valve to the radio AI.
    private void UpdateRadio()
    {
        if (radioChat == null) return;

        // Apply alignment first so the live valve command stays at the end of the prompt
        if (PlayerPrefs.HasKey(OllamaNPCChat.AlignmentKey))
            radioChat.SetOperatorAlignment(PlayerPrefs.GetInt(OllamaNPCChat.AlignmentKey, 0) == 1);

        radioChat.UpdateMissionContext(BuildInstructions(), BuildFallbackHint());
    }

    private string GaugeReadout()
    {
        return "A=" + pressures[0] + ", B=" + pressures[1] + ", C=" + pressures[2] + ", D=" + pressures[3];
    }

    private string BuildInstructions()
    {
        string aiName = PlayerPrefs.GetString(MainMenu.OperatorNameKey, "Ops");
        if (string.IsNullOrWhiteSpace(aiName)) aiName = "Ops";

        var sb = new StringBuilder();
        sb.Append(level2Instructions.Replace("{NAME}", aiName.Trim())).Append(" ");

        if (IsSolved)
        {
            bool toldTruth = PlayerPrefs.GetInt(OllamaNPCChat.AlignmentKey, 0) == 1;
            sb.Append("STATUS: SOLVED. The pumps are running and the corridor is draining. ")
              .Append("NEXT OBJECTIVE: Tell the diver to head down the corridor to the Final Chamber lab door. ")
              .Append("If the diver asks about the Medical Override Code or locked lab door, tell them to search the side rooms and flooded offices off the Pump Room corridor for the written Medical Override Code note/file (which automatically logs into their notebook), then return to the Final Chamber keypad. ");

            if (toldTruth)
                sb.Append("STANCE: Because the diver told you the truth earlier, insist on saving Dr. Okafor's life over the company research data.");
            else
                sb.Append("STANCE: Because the diver hid the truth earlier, insist on securing the company research data over Dr. Okafor.");

            return sb.ToString();
        }

        if (!playerReportedGauges)
        {
            if (HandleStillMissing())
            {
                string letter = Letters[missingHandleIndex];
                sb.Append($"If the diver says Valve {letter} is missing its handle, tell them to find the spare red handle in the side corridors and attach it. ");
            }
            sb.Append("You CANNOT see the gauge numbers yet. Ask the diver to read all four gauge numbers (A, B, C, and D) to you before giving any valve turn order. Do NOT guess any gauge numbers.");
            return sb.ToString();
        }

        if (HandleStillMissing())
        {
            string letter = Letters[missingHandleIndex];
            sb.Append($"NOTE: Valve {letter} still needs its spare red handle from the side corridors attached before it can be turned. ");
        }

        List<int> solution = FindSolution(pressures);
        if (solution != null && solution.Count > 0)
        {
            int nextIdx = solution[0];
            string nextValve = Letters[nextIdx];
            string reason = GetSafeReason(pressures, nextIdx);

            sb.Append("LIVE GAUGES: ").Append(GaugeReadout()).Append(" (goal: all <= ").Append(safeLevel).Append("). ")
              .Append("Do NOT say any gauge is stable unless it is <= ").Append(safeLevel).Append(". ")
              .Append("REQUIRED REPLY: Tell the diver to turn ONLY Valve ").Append(nextValve)
              .Append(" next because ").Append(reason).Append(". Mention no other valve.");
        }

        return sb.ToString();
    }

    // Shown by the radio if Ollama is offline, so the puzzle can still be finished.
    private string BuildFallbackHint()
    {
        if (IsSolved)
            return "[STATIC / OFFLINE MANUAL BACKUP] Pumps running. Head through the corridor to the Final Chamber.";

        List<int> solution = FindSolution(pressures);
        string nextValve = solution != null && solution.Count > 0 ? Letters[solution[0]] : "?";

        string handleNote = HandleStillMissing()
            ? " Valve " + Letters[missingHandleIndex] + " is missing its handle: find it in the side corridors and attach it."
            : "";

        return "[STATIC / OFFLINE MANUAL BACKUP] Gauges " + GaugeReadout() +
               ". Bring all gauges to " + safeLevel + " or lower. Safest next valve: " + nextValve + "." + handleNote;
    }
}