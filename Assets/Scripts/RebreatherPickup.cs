using UnityEngine;

// RebreatherPickup.cs
// Put this on the emergency locker (the cabinet in the Pump Room).
// Look at it and press [E] to take the rebreather.
public class RebreatherPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private Rebreather playerRebreather;     // the Rebreather on the Player (found automatically if empty)
    [SerializeField] private GameObject rebreatherModel;      // optional: a visible rebreather inside the locker to hide when taken

    private bool taken;

    private void Start()
    {
        if (playerRebreather == null) playerRebreather = FindFirstObjectByType<Rebreather>();
    }

    // Shown on screen as "[E] Take Rebreather".
    public string GetPromptText()
    {
        return taken ? "Emergency Locker (empty)" : "Take Rebreather";
    }

    public void Interact()
    {
        if (taken || playerRebreather == null) return;

        taken = true;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayItemPickup();
        playerRebreather.GiveRebreather();

        if (rebreatherModel != null) rebreatherModel.SetActive(false);
    }
}