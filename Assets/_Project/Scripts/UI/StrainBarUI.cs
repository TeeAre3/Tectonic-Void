using UnityEngine;
using UnityEngine.UI;

public class StrainBarUI : MonoBehaviour
{
    [SerializeField] private StrainMeter meter;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private Color normalColor = new Color(0.3f, 0.8f, 0.9f);
    [SerializeField] private Color dangerColor = new Color(0.8f, 0.1f, 0.2f);

    [System.Obsolete]
    private void Start()
    {
        if (meter == null) meter = FindFirstObjectByType<StrainMeter>();
        if (meter == null) return;

        meter.Changed += OnChanged;
        OnChanged(meter.Current, meter.Max);
    }

    private void OnDestroy()
    {
        if (meter != null) meter.Changed -= OnChanged;
    }

    private void OnChanged(float current, float max)
    {
        float n = max > 0f ? current / max : 0f;
        fill.anchorMax = new Vector2(n, 1f);
        fillImage.color = Color.Lerp(normalColor, dangerColor, n);
    }
}