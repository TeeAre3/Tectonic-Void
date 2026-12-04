using System;
using UnityEngine;

[RequireComponent(typeof(PlatformControl))]
public class StrainMeter : MonoBehaviour
{
    [Header("Strain")]
    [SerializeField] private float maxStrain = 100f;
    [SerializeField] private float strainPerPush = 5f;

    [Header("Decay (0 = brak spadku)")]
    [SerializeField] private float decayDelay = 2f;
    [SerializeField] private float decayPerSecond = 3f;

    [Header("Debug")]
    [SerializeField] private bool logChanges = true;

    private PlatformControl control;
    private float lastPushTime;

    public float Current { get; private set; }
    public float Max => maxStrain;
    public bool IsOverloaded { get; private set; }

    public event Action<float, float> Changed;
    public event Action<Platform> Overloaded;

    private void Awake() => control = GetComponent<PlatformControl>();
    private void OnEnable() => control.PlatformPushed += OnPlatformPushed;
    private void OnDisable() => control.PlatformPushed -= OnPlatformPushed;

    private void Update()
    {
        if (IsOverloaded || Current <= 0f || decayPerSecond <= 0f) return;
        if (Time.time - lastPushTime < decayDelay) return;

        Current = Mathf.Max(0f, Current - decayPerSecond * Time.deltaTime);
        Changed?.Invoke(Current, maxStrain);
    }

    private void OnPlatformPushed(Platform platform)
    {
        if (IsOverloaded) return;

        lastPushTime = Time.time;
        Current = Mathf.Min(maxStrain, Current + strainPerPush);
        if (logChanges) Debug.Log($"Strain {Current}/{maxStrain}");
        Changed?.Invoke(Current, maxStrain);

        if (Current >= maxStrain)
        {
            IsOverloaded = true;
            if (logChanges) Debug.Log($"Strain OVERLOAD on {platform.name}");
            Overloaded?.Invoke(platform);
        }
    }

    public void ResetStrain(float value = 0f)
    {
        Current = Mathf.Clamp(value, 0f, maxStrain);
        IsOverloaded = false;
        Changed?.Invoke(Current, maxStrain);
    }

    [ContextMenu("Reset strain")]
    private void DebugReset() => ResetStrain();
}