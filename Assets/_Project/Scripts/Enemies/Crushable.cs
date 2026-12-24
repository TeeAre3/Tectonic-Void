using UnityEngine;

[RequireComponent(typeof(Health))]
public class Crushable : MonoBehaviour
{
    private Health health;

    public event System.Action Crushed;

    private void Awake() => health = GetComponent<Health>();

    public void Crush()
    {
        if (health.IsDead) return;

        Crushed?.Invoke();
        health.InstaDeath();
    }
}