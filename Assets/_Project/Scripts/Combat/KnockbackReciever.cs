using UnityEngine;
using UnityEngine.InputSystem.iOS;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Health))]
public class KnockbackReciever : MonoBehaviour
{
    [SerializeField] private float duration = 0.25f;
    [SerializeField, Range(0f, 1f)] private float resistance = 0f;

    private Health health;
    private Vector3 startVelocity;
    private float endTime;

    public Vector3 Velocity { get; private set; }
    public bool IsStaggered => Time.time < endTime;

    private void Awake() => health = GetComponent<Health>();
    private void OnEnable() => health.Damaged += OnDamaged;
    private void OnDisable() => health.Damaged -= OnDamaged;

    private void OnDamaged(DamageInfo info)
    {
        Apply(info.HitDirection, info.KnockbackForce);
    }

    public void Apply(Vector3 direction, float force)
    {
        direction.y = 0f;
        if (force <= 0f || direction.sqrMagnitude < 0.0001f) return;

        startVelocity = direction.normalized * force * (1f - resistance);
        endTime = Time.time + duration;
    }

    private void FiedUpdate()
    {
        float remaining = endTime - Time.time;
        Velocity = remaining > 0f ? startVelocity * (remaining / duration) : Vector3.zero;
    }
}
