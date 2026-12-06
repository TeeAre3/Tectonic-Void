using TMPro;
using UnityEngine;

public class StabilizeUI : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    private Stabilizer stabilizer;

    [System.Obsolete]
    private void Start()
    {
        stabilizer = FindFirstObjectByType<Stabilizer>();
        if (stabilizer != null) stabilizer.PromptChanged += OnPrompt;
        text.text = "";
    }

    private void OnDestroy()
    {
        if (stabilizer != null) stabilizer.PromptChanged -= OnPrompt;
    }

    private void OnPrompt(string s) => text.text = s;
}