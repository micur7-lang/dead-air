
using UnityEngine;

public class FloodedZoneTrigger : MonoBehaviour
{
    // This connects the flooded area to our oxygen system.
    public OxygenSystem oxygenSystem;

    // We will assign our player here in Unity.
    public Transform player;

    // Runs when something enters the flooded area.
    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering is our player.
        if (IsPlayer(other))
        {
            Debug.Log("Player entered the flooded corridor.");

            // Start decreasing oxygen.
            if (oxygenSystem != null)
            {
                oxygenSystem.ResumeOxygen();
            }
        }
    }

    // Runs when something leaves the flooded area.
    private void OnTriggerExit(Collider other)
    {
        // Check if our player is leaving.
        if (IsPlayer(other))
        {
            Debug.Log("Player left the flooded corridor.");

            // Stop decreasing oxygen.
            if (oxygenSystem != null)
            {
                oxygenSystem.PauseOxygen();
            }
        }
    }

    // Checks the player and any collider attached to its children.
    private bool IsPlayer(Collider other)
    {
        if (player == null)
            return false;

        return other.transform == player ||
               other.transform.IsChildOf(player);
    }
}
