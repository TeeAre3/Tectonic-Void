using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button mainMenuButton;

    private CanvasGroup group;
    private PlayerControls controls;
    private PlayerDeath playerDeath;
    
    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        SetVisible(false);

        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(GameFlow.Restart);
        quitButton.onClick.AddListener(GameFlow.Quit);

        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GameFlow.LoadMenu);

        controls = new PlayerControls();
    }

    private void Update()
    {
        if(!GameState.IsPaused || EventSystem.current == null) return;

        if(EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    [System.Obsolete]
    private void Start() => playerDeath = FindFirstObjectByType<PlayerDeath>();

    private void OnEnable()
    {
        controls.Player.Enable();
        controls.Player.Pause.performed += OnPause;
    }

    private void OnDisable()
    {
        controls.Player.Pause.performed -= OnPause;
        controls.Player.Disable();
    }

    private void OnDestroy()
    {
        if(controls != null) controls.Dispose();
    }

    private void OnPause(InputAction.CallbackContext ctx)
    {
        if (playerDeath != null && playerDeath.IsDead) return;

        if (GameState.IsPaused) Resume();
        else Pause();
    }

    private void Pause()
    {
        GameState.SetPaused(true);
        SetVisible(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private void Resume()
    {
        GameState.SetPaused(false);
        SetVisible(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.blocksRaycasts = visible;
        group.interactable = visible;
    }
}
