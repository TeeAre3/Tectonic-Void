using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SerumUI : MonoBehaviour
{
    [SerializeField] private PlayerSerum serum;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private Image icon;

    [Header("Klawisze")]
    [SerializeField] private string keyboardKey = "E";
    [SerializeField] private string gamepadKey = "LB";

    [Header("Kolory")]
    [SerializeField] private Color availableColor = Color.white;
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.35f);

    private void Start()
    {
        if (serum == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) serum = player.GetComponent<PlayerSerum>();
        }

        InputSchemeTracker.Changed += OnSchemeChanged;

        if (serum != null) serum.ChargesChanged += OnChargesChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        InputSchemeTracker.Changed -= OnSchemeChanged;
        if (serum != null) serum.ChargesChanged -= OnChargesChanged;
    }

    private void OnChargesChanged(int current, int max) => Refresh();
    private void OnSchemeChanged(InputScheme scheme) => Refresh();

    private void Refresh()
    {
        if (serum == null) return;

        bool hasCharges = serum.Charges > 0;
        Color color = hasCharges ? availableColor : emptyColor;

        countText.text = $"x{serum.Charges}";
        countText.color = color;

        if (keyText != null)
        {
            keyText.text = InputSchemeTracker.Current == InputScheme.Gamepad
                ? $"[{gamepadKey}]"
                : $"[{keyboardKey}]";
            keyText.color = color;
        }

        if (icon != null)
        {
            icon.enabled = icon.sprite != null;
            icon.color = color;
        }
    }
}