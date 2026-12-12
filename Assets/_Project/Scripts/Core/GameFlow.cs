using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFlow
{
    public const string MenuScene = "MainMenu";

    public static void LoadMenu()
    {
        GameState.SetPaused(false);
        SceneManager.LoadScene(MenuScene);
    }

    public static void Restart()
    {
        GameState.SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void Quit()
    {
        GameState.SetPaused(false);
        UnityEditor.EditorApplication.isPlaying = false;
    }
}