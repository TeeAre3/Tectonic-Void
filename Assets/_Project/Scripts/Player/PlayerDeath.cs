using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody))]
public class PlayerDeath : MonoBehaviour
{
    private Health health;
    private Rigidbody rb;
    public bool IsDead => health.IsDead;

    public event System.Action Died;

    private void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable() => health.Died += OnDied;
    private void OnDisable() => health.Died -= OnDied;

    private void OnDied()
    {
        Disable<PlayerSerum>();
        Disable<Stabilizer>();
        Disable<PlayerAttack>();
        Disable<PlayerDash>();
        Disable<PlatformControl>();
        Disable<PlayerMovement>();

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        Debug.Log("Player is dead");
        Died?.Invoke();
    }

    private void Disable<T>() where T : Behaviour
    {
        T c = GetComponent<T>();
        if (c != null) c.enabled = false;
    }
}