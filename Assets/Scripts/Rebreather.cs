using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Rebreather.cs
// Level 2 power-up. Put this on the Player.
// After picking it up, press [R] to use it: oxygen stops draining for a few seconds.
// One charge per attempt (restarting Level 2 gives it back, because the scene reloads).
public class Rebreather : MonoBehaviour
{
    [Header("References (found automatically if left empty)")]
    [SerializeField] private OxygenSystem oxygenSystem;
    [SerializeField] private OllamaNPCChat radioChat;

    [Header("HUD")]
    [SerializeField] private TMP_Text statusText;   // e.g. "REBREATHER: READY [R]" under the oxygen text

    [Header("Settings")]
    [SerializeField] private float duration = 15f;  // seconds of air while it's on

    public bool HasRebreather { get; private set; }
    public bool IsActive { get; private set; }

    private float timeLeft;

    private void Start()
    {
        if (oxygenSystem == null) oxygenSystem = FindFirstObjectByType<OxygenSystem>();
        if (radioChat == null) radioChat = FindFirstObjectByType<OllamaNPCChat>();
        UpdateText();
    }

    // Called by RebreatherPickup when the player takes it from the locker.
    public void GiveRebreather()
    {
        HasRebreather = true;
        UpdateText();
        ShowMessage("PICKED UP: REBREATHER � PRESS [R] TO USE");
    }

    private void Update()
    {
        if (IsActive)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Deactivate();
            else UpdateText();
            return;
        }

        if (!HasRebreather) return;

        // Don't use it by accident while typing to the radio.
        if (radioChat != null && radioChat.IsChatOpen) return;

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            if (SoundManager.Instance != null) SoundManager.Instance.PlayRebreather();
            Activate();
    }

    private void Activate()
    {
        IsActive = true;
        HasRebreather = false;   // one charge
        timeLeft = duration;

        if (oxygenSystem != null) oxygenSystem.SetRebreather(true);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayRebreather();
        ShowMessage("REBREATHER ON");
        UpdateText();
    }

    private void Deactivate()
    {
        IsActive = false;
        if (oxygenSystem != null) oxygenSystem.SetRebreather(false);
        ShowMessage("REBREATHER EMPTY");
        UpdateText();
    }

    private void OnDisable()
    {
        // Never leave the oxygen paused if this object is turned off.
        if (IsActive && oxygenSystem != null) oxygenSystem.SetRebreather(false);
    }

    private void UpdateText()
    {
        if (statusText == null) return;

        if (IsActive)
            statusText.text = "REBREATHER: " + Mathf.CeilToInt(timeLeft) + "s";
        else if (HasRebreather)
            statusText.text = "REBREATHER: READY [R]";
        else
            statusText.text = "";
    }

    private void ShowMessage(string message)
    {
        if (HudMessage.Instance != null) HudMessage.Instance.Show(message);
    }
}