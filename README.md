# Dead Air - An AI-Driven First-Person Sci-Fi Puzzle Game

**Dead Air** is a first-person sci-fi underwater survival and puzzle game set 300 meters below the ocean surface inside **Station 84** following a major earthquake. As a repair diver running low on oxygen, you communicate over Channel 7 radio with **Ops (or a customizable operator name)** (an AI-powered radio operator aboard the surface vessel *Meridian*) to decode emergency manuals, stabilize flooded pump systems, and decide the fate of Station 84's surviving crew and research data.

---

## Team Members & AI-Use Disclosure

* **Team Members:**
  * **Amit Bhattarai**
  * **Michael Curbeam**

* **AI-Use Disclosure:**
  * **In-Game Runtime AI:** The game uses a local Large Language Model (`llama3.2:3b`) served via **Ollama** (`http://127.0.0.1:11434/api/chat`) to power real-time, context-aware radio conversations with the surface operator (`OllamaNPCChat.cs`).
  * **Development Assistance:** Generative AI (ChatGPT / Gemini / Claude) was used during development to adapt the Lab 5.1 provided `OllamaNPCChat.cs` template script for multi-level mission prompts, dynamic player-alignment tracking for the Level 1 ending choice, and our general game design. It was also used for level-design troubleshooting, implementing new concepts such as mouse locking/unlocking, interacting with objects, and mouse sensitivity manipulation, and README formatting. All AI help was reviewed and playtested by us.

---

## Unity Version & How to Run the Project

* **Unity Editor Version:** **Unity 6** (`6000.0.56f1`)
* **Prerequisites:**
  * [Unity Hub](https://unity.com/download) with Unity 6 installed
  * [Ollama](https://ollama.com/) installed locally with the `llama3.2:3b` model pulled (optional—the game includes an automatic offline fallback mode if Ollama is not running)

### AI Setup + Game/download Setup 
1. **Start Local AI Service:**
   * Open a terminal and ensure the model is downloaded:
     ```bash
     ollama pull llama3.2:3b
     ```
   * Start the Ollama server (if it is not already running in the background):
     ```bash
     ollama serve
     ```
2. **Open in Unity:**
   * Launch **Unity Hub**, click **Add → Add project from disk**, and select the root `Dead Air` project folder.
   * Open the project in **Unity 6**.
3. **Run the Game:**
   * In the **Project** window, navigate to `Assets/Scenes/` and double-click **`MainMenu.unity`**.
   * Verify in **File → Build Profiles (or Build Settings)** that `MainMenu`, `Level1_UpperDeck`, and `Level2_LowerDeck` are included in the scene list.
   * Click the **Play** button at the top of the Unity Editor (optionally enter a custom Radio Operator name on the Start Screen, then click **Start**).

---

## Controls & Full Walkthrough

### Controls
| Input | Action |
| :--- | :--- |
| **Mouse Move** | Look / Aim (First-Person Camera) |
| **W / A / S / D** | Move Forward / Left / Backward / Right |
| **Space** | Advance/Skip transition prompts (`[Press SPACE to continue]`) |
| **E** | Interact with items such as terminals, notes, and valves |
| **T** | Open Channel 7 Radio (AI Chat) — pauses player movement while typing |
| **Enter** | Transmit message to the Radio Operator while chat is open |
| **Tab** | Close Channel 7 Radio and return to movement |
| **N** | Save override code to Notebook (while viewing a code file in Level 2) |
| **Left Mouse Click** | Click menu buttons, pause/sensitivity sliders, and UI prompts |

---

### Full Walkthrough (Both Levels)

#### Level 1: Upper Deck (`Level1_UpperDeck`)
1. **Orient & Inspect the Blast Door:**
   * After reading the opening mission briefing (`Space`), check your HUD `OBJECTIVE:` indicator. Your goal is to unlock the sealed **Blast Door** leading to the lower deck.
   * Inspect the keypad/symbols near the Blast Door, then press **`T`** to open the radio and talk to **Ops**.
2. **Decode the Four Glyphs:**
   * Explore the Upper Deck room and locate the **4 glyph pillars** (or locate the partial **Security Note** in the deck and find the remaining 2 glyph pillars not covered on the note).
   * Press **`T`** and describe the glyph symbols (and/or the hint note text) to **Ops**, then press **`Enter`**.
   * Ops will cross-reference the Station 84 emergency manual and give you the four-symbol sequence (It's random every time you play and displayed in the console for playtesting):
   **Glyph Symbols:**
     1. **Anchor** *(Circle resting over three horizontal lines)*
     2. **Beacon** *(Circle flanked by left and right chevrons `<o>`)*
     3. **Bulkhead** *(Cross enclosed inside square brackets `[+]`)*
     4. **Trench** *(Tall hollow diamond bisected by a horizontal line)*
   * *(If Ollama is offline, the radio automatically displays the cached manual backup of the exact sequence.)*
3. **Unlock the Blast Door & Make Your Choice:**
   * Interact (`E`) with the Blast Door controls and enter the 4-symbol sequence.
   * Before descending to the lower deck, you encounter the station director's private log regarding the earthquake risk. Choosing whether to **Tell Ops the truth** or **Keep it Secret** changes and saves your alignment (`ToldOperatorTruth`) and shapes Ops' priorities in Level 2.
   * Proceed through the unlocked Blast Door to transition to `Level2_LowerDeck`.

#### Level 2: Lower Deck (`Level2_LowerDeck`)
1. **(Optional) Gear Up (Rebreather Pickup):**
   * Upon entering `Level2_LowerDeck`, your HUD updates with the lower-deck objective and your oxygen begins draining (`0.35%/s` in dry rooms, `3.5%/s` in flooded corridors).
   * (Optional) Walk up to the equipment **cabinet** in the Pump Room holding the glowing yellow/cyan **Rebreather** model and press **`E`** to equip and use it, extending your breathable air supply by 45 seconds.
2. **Find the Missing Valve Handle in the Side Corridors:**
   * Inspect the main **Pump Room** valve. One valve is missing its red wheel handle and cannot turn.
   * Asking **Ops** (`T`) about the stuck valve prompts Ops to direct you to search the **side corridors** off the main Pump Room where the handle came loose during the earthquake.
   * Explore the branching hallways of the Pump Room.
   * Locate the **spare red Valve Handle** at the end of one of the hallways and press **`E`** to pick it up. Return to the broken valve in the Pump Room and press **`E`** to reattach it.
3. **Solve the Pressure Valve Puzzle:**
   * Each valve starts at a different pressure reading; your goal is to shift all valves to **25 or under** before running out of oxygen.
   * Because turning one valve affects connected pipes/neighboring valves, you can either calculate the adjustments directly or press **`T`** to tell **Ops** the current valve readings so Ops can recommend the optimal turns.
   * Once all valves are at **25 or below**, the pump stabilizes and the oxygen drain stops.
4.   **Collect Override Code Files:** 
    * After completing the puzzle, walking down the newly opened main hallway triggers the final choice chamber. However, you must have at least one override code saved in your notebook to unlock an ending.
    * Go back to the hallway where you found the valve handle and search the tables beside it for the **Medical Override Code** and **Research Uplink Code** files.
    * While inspecting a code file (`E`), press **`N`** to record its 4-digit code into your notebook (these codes randomize every playthrough).
5. **Choose Your Ending:**
   * With the lower deck stabilized and the override codes collected, proceed back down the main connecting corridor to the control room on the far side of the deck.
   * Once you walk through the end of the hallway, the choice screen triggers where you choose one of **two endings**:
     * **Ending 1 — Save Dr. Okafor:** Prioritize the medical rescue override to save **Dr. Okafor**, who is trapped in the flooded lower section.
     * **Ending 2 — Secure Company Data:** Prioritize the corporate uplink override to transmit Station 84's research files back to the company aboard the *Meridian*.
   * To choose an ending, you click whichever one you want to choose, and then enter the override code that you collected to beat the game. 

---

## AI Setup & Technical Architecture Explanation

### Model & Connection Architecture
* **Service & Model:** Local **Ollama** server running **`llama3.2:3b`** (zero external cloud dependencies; **no private API keys are used or stored**).
* **Unity Integration (`Assets/Scripts/OllamaNPCChat.cs`):**
  * Attached to the `AIChatManager` GameObject in each gameplay scene.
  * Sends asynchronous HTTP `POST` requests via `UnityWebRequest` to `http://127.0.0.1:11434/api/chat` with `stream = false` and a `180s` timeout.
  * Runs a silent startup coroutine (`WarmupOllamaModel()`) on scene load to preload `llama3.2:3b` into RAM so the player's first radio transmission responds quickly.
  * Maintains full conversation continuity within a level by storing every `"user"` and `"assistant"` exchange in a local `history` list and resending the `"system"` prompt + conversation history on each turn.

### Gameplay Role & Dynamic Context
* **In-World Puzzle Partner:** 'Ops' acts as a diegetic radio operator who holds Station 84's technical schematics while the player acts as eyes and hands on the ground.
* **Dynamic Prompt Injection:**
  * `SetOperatorName()` personalizes the system prompt and radio header (`RADIO · CHANNEL 7 // <NAME>`) using the name entered on the Start Screen (`PlayerPrefs`).
  * `SetOperatorAlignment()` appends behavioral directives depending on whether the player told Ops the truth about the director's earthquake log (protective of survivors vs. loyal to company data).
  * `UpdateMissionContext()` and `AppendMissionContext()` swap the system instructions between Level 1 (glyph manual) and Level 2 (valve puzzle + missing handle in the side corridors).
* **Code-Side Puzzle Verification & Pathfinding (`GlyphSequenceRandomizer.cs` & `ValvePuzzle.cs`):**
  - **Level 1 (`GlyphSequenceRandomizer.cs`):** Tracks which glyphs the player has accurately described in chat (`RegisterPlayerChatDescription()`) and checks `PlayerInventory` for the Security Note before dynamically flipping `{STATUS_RULE}` from `PUZZLE STATUS: LOCKED` to `PUZZLE STATUS: VERIFIED COMPLETE`— preventing the AI from leaking the randomized blast door code early.
  - **Level 2 (`ValvePuzzle.cs`):** Gates live gauge telemetry behind `RegisterPlayerGaugeReport()` until the player actually reads and reports at least two gauge numbers in chat, and runs a Breadth-First Search (`FindSolution()`) across valid pressure states to compute the shortest safe valve sequence (`B → C → D → A → D`) and inject the exact next safe valve into the operator's prompt.

### Offline Fallback System (No Soft-Locks)
* To guarantee the game remains 100% playable even if Ollama is not installed, not running, returns an empty response, or fails JSON parsing, `OllamaNPCChat.cs` implements an automatic **`offlineFallbackHint`** system:
  * Whenever `UnityWebRequest` returns an error or invalid payload, the radio displays a red system notice (`"Signal interference — loading cached manual backup."`) followed immediately by the level-specific `offlineFallbackHint` containing the exact puzzle key/instructions needed to progress.

---

## Sources & Credits

* **3D Environment & Modular Assets:**
  * *Sci-Fi Styled Modular Pack* by **karboosx** — Unity Asset Store (Standard Unity Asset Store EULA)
  * *SUIMONO Water System* by **Tanuki Digital** — Unity Asset Store (Standard Unity Asset Store EULA) / Imported into project packages during prototyping (unused in final scenes)
* **UI & Text Rendering:**
  * *TextMesh Pro* — Unity Technologies
* **Audio & Sound Effects (Pixabay — Royalty-Free License):**
  * **Level 1 Background Music:** *Chorus Ambient Pad* by Black_Kumizhi via Pixabay (Royalty Free / CC0)
  * **Bad Ending Sound Effect :** *Deep Haunting Drone* by DRAGON-STUDIO via Pixabay (Royalty Free / CC0)
  * **Menu Background Music:** *Deep Sea Underwater Ambience* by DRAGON-STUDIO via Pixabay (Royalty Free / CC0)
  * **AI Reply SFX:** *New Notification - 3* by DRAGON-STUDIO via Pixabay (Royalty Free / CC0)
  * **Valve Turn SFX:** *release_air_pffft* by freesound_community via Pixabay (Royalty Free / CC0)
  * **Blast Door Opening SFX:** *Spaceship Door Opening* by freesound_community via Pixabay (Royalty Free / CC0)
  * **Level 2 Background Music:** *Tension Drones* by freesound_community via Pixabay (Royalty Free / CC0)
  * **Good Ending Sound Effect:** *Soft Piano - 100 BPM* by royalty_free_music via Pixabay (Royalty Free / CC0)
  * **Radio Open SFX:** *Button Click* by ToneMarrow via Pixabay (Royalty Free / CC0)
  * **Incorrect Valve Turn SFX:** *Wrong Answer Beep* by Universfield via Pixabay (Royalty Free / CC0)
  * **Item Pickup SFX:** *Item Pickup (3)* by Yodguard via Pixabay (Royalty Free / CC0)
  * **Rebreather Activation SFX:** *Normal Breath Loop* by Yoo_Game_Art via Pixabay (Royalty Free / CC0)
  * **Level 2 Valve Puzzle Success SFX:** *Digital Success Chime* by ZenoSounds via Pixabay (Royalty Free / CC0)
* **Code & Course Reference:**
  * Base `OllamaNPCChat.cs` architecture adapted from **COSC 332 Lab 5.1** (`OllamaNPCChat.cs` reference template) and customized for *Dead Air*.

---

## Playtesting & Iterative Improvements

We conducted structured playtesting with **two outside playtesters** (Amit's friend and Michael's younger brother) across both levels and implemented the following changes based on their observations:

1. **In-Game Mouse Sensitivity Controls:**
   * *Finding:* Both testers noted that camera look speed felt too slow or janky and having to back out to the Main Menu to adjust sensitivity interrupted gameplay.
   * *Change Made:* Added an accessible in-game mouse sensitivity adjustment option when you pause the game so players can tune camera look speed on the fly without restarting their run.
2. **3D Rebreather Model & Visual Readability:**
   * *Finding:* Both testers walked right past the Rebreather pickup in the dark Pump Room because there was no visible model for the rebreather and it just blended into the cabinet.
   * *Change Made:* Built a custom 3D Rebreather model (`Rebreather_Visual`) with a cyan beacon point light attached to it, wired into `RebreatherPickup.cs` so players immediately spot it and see it disappear upon pickup.
3. **Level 2 Oxygen Pacing & Branching Hallway Navigation:**
   * *Finding:* Both testers felt overwhelmed in Level 2 because oxygen drained too quickly while juggling three tasks at once — typing to the AI operator, hunting for the missing valve handle, and solving the multi-valve puzzle.
   * *Change Made:* Slowed the general Level 2 oxygen drain rate (`generalOxygenLossPerSecond = 0.35`).
