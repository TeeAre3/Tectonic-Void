using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.Editor;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [Header("Źródło")]
    [SerializeField] private Health health;

    [Header("Pasek")]
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillimage;
    [SerializeField] private Color fullColor = new Color(0.35f, 0.85f, 0.45f);
    [SerializeField] private Color lowColor = new Color(0.85f, 0.15f, 0.2f);

    [Header("Ślad obrażeń")]
    [SerializeField] private RectTransform trail;
    [SerializeField] private float trailDelay = 0.4f;
    [SerializeField] private float trailSpeed = 0.8f;

    [Header("Tekst")]
    [SerializeField] private TMP_Text valueText;

    private float target = 1f;
    private float trailValue = 1f;
    private float trailWaituntil;

    private void Start()
    {
        if (health == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) health = player.GetComponent<Health>();
        }
    }

    private void OnDestroy()
    {
        if (health != null) health.Changed -= OnChanged;
    }

    private void OnChanged(float current, float max)
    {
        float previous = target;
        target = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        fill.anchorMax = new Vector2(target, 1f);
        fillimage.color = Color.Lerp(lowColor, fullColor, target);

        if(valueText != null)
            valueText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";

        if (target < previous) trailWaituntil = Time.time + trailDelay;
        else trailValue = Mathf.Max(trailValue, target); ;
    }

    private void Update()
    {
        if (trail == null) return;

        if (trailValue > target && Time.time >= trailWaituntil)
        {
            trailValue = Mathf.MoveTowards(trailValue, target, trailSpeed * Time.deltaTime);
            ApplyTrail();
        }
        else if (trailValue < target)
        {
            trailValue = target;
            ApplyTrail();
        }
    }

    private void ApplyTrail()
    {
        if (trail != null) trail.anchorMax = new Vector2(trailValue, 1f);
    }
}
