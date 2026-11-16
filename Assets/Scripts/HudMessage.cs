using System.Collections;
using TMPro;
using UnityEngine;

// HudMessage.cs
// Shows a short message in the middle of the screen, then fades it out.
// Put this on a TextMeshPro text in the HUD Canvas.
// Call Show("YOUR MESSAGE") from any UnityEvent (On Solved, On Mistake, buttons, etc.)
// or from code: HudMessage.Instance.Show("...").
[RequireComponent(typeof(TMP_Text))]
public class HudMessage : MonoBehaviour
{
    public static HudMessage Instance { get; private set; }

    [SerializeField] private float showTime = 3f;   // seconds fully visible
    [SerializeField] private float fadeTime = 1f;   // seconds to fade out

    private TMP_Text messageText;
    private Coroutine running;

    private void Awake()
    {
        Instance = this;
        messageText = GetComponent<TMP_Text>();
        messageText.text = "";
        messageText.alpha = 0f;
    }

    // Shows the message with the default timing.
    public void Show(string message)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(ShowRoutine(message));
    }

    private IEnumerator ShowRoutine(string message)
    {
        messageText.text = message;
        messageText.alpha = 1f;

        yield return new WaitForSeconds(showTime);

        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            messageText.alpha = 1f - (elapsed / fadeTime);
            yield return null;
        }

        messageText.alpha = 0f;
        messageText.text = "";
        running = null;
    }
}