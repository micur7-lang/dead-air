using UnityEngine;

public class InventoryPickup : MonoBehaviour, IInteractable
{
    public string itemName = "Security Note";
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    public string GetPromptText()
    {
        return "Pick up " + itemName;
    }

    public void Interact()
    {
        PlayerInventory inv = FindFirstObjectByType<PlayerInventory>();
        if (inv != null)
        {
            inv.AddItem(itemName);
            if (SoundManager.Instance != null) SoundManager.Instance.PlayItemPickup();
            gameObject.SetActive(false);
        }
    }
}