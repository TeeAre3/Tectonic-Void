using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private string gameScene = "Sandbox"; //do zmiany przy gotowym poziomie!!!!!!!!!

    private void Awake()
    {
        GameState.SetPaused(false);
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(GameFlow.Quit);
    }

    private void Start()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void Update()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void Play() => SceneManager.LoadScene(gameScene);
}
