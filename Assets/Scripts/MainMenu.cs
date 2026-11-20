using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "Level1_UpperDeck";
    [SerializeField] private TMP_InputField operatorNameInput;

    public const string OperatorNameKey = "OperatorName";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        if (operatorNameInput != null) // If the operator name input field is assigned, load the saved operator name from PlayerPrefs and set it as the input field's text
        {
            string saved = PlayerPrefs.GetString(OperatorNameKey, "");
            if (!string.IsNullOrEmpty(saved))
                operatorNameInput.text = saved; // Set the input field's text to the saved operator name
        }
    }

    public void StartGame()
    {
        string chosenName = (operatorNameInput != null && !string.IsNullOrWhiteSpace(operatorNameInput.text)) // If the operator name input field is assigned and not empty, use its trimmed text as the chosen name; otherwise, use "Ops" as the default name
            ? operatorNameInput.text.Trim()
            : "Ops";

        PlayerPrefs.SetString(OperatorNameKey, chosenName);
        PlayerPrefs.Save();

        SceneManager.LoadScene(firstLevelScene);
    }
}