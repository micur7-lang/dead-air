using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "Level1_UpperDeck";

    public void StartGame()
    {
        SceneManager.LoadScene(firstLevelScene);
    }
}