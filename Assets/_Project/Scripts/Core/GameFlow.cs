using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFlow
{
    public static void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void Quit()
    {
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPlaying = false;
    }
}