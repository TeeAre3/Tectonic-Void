using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Health))]
public class KnockbackReceiver : MonoBehaviour
{
    [SerializeField] private float duration = 0.25f;
    [SerializeField, Range(0f, 1f)] private float resistance = 0f;

    [Header("Manekiny bez własnego ruchu")]
    [SerializeField] private bool moveBodyDirectly = false;

    [Header("Debug (temporary)")]
    [SerializeField] private bool logKnockback = true;

    private Health health;
    private Rigidbody rb;
    private Vector3 startVelocity;
    private float endTime;

    public Vector3 Velocity { get; private set; }
    public bool IsStaggered => Time.time < endTime;

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
    }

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

    private void FixedUpdate()
    {
        float remaining = endTime - Time.time;
        Velocity = (remaining > 0f && duration > 0f) ? startVelocity * (remaining / duration) : Vector3.zero;

        if (moveBodyDirectly && rb != null && Velocity.sqrMagnitude > 0f)
            rb.MovePosition(rb.position + Velocity * Time.fixedDeltaTime);
    }
}