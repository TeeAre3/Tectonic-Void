using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DeathScreen : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private float showDelay = 1f;
    [SerializeField] private float fadeSpeed = 2f;

    private CanvasGroup group;
    private PlayerDeath playerDeath;
    private float showAt = -1f;
    private bool shown;

    private void Awake()    
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        restartButton.onClick.AddListener(GameFlow.Restart);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GameFlow.LoadMenu);
    }

    [System.Obsolete]
    private void Start()
    {
        playerDeath = FindFirstObjectByType<PlayerDeath>();
        if (playerDeath != null) playerDeath.Died += OnPlayerDied;
    }

    private void OnDestroy()
    {
        if (playerDeath != null) playerDeath.Died -= OnPlayerDied;
    }

    private void OnPlayerDied() => showAt = Time.unscaledTime + showDelay;

    private void Update()
    {
        if (showAt < 0f) return;

        if (!shown && Time.unscaledTime >= showAt)
        {
            shown = true;
            group.blocksRaycasts = true;
            group.interactable = true;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        if (shown)
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, fadeSpeed * Time.unscaledDeltaTime);
    }
}