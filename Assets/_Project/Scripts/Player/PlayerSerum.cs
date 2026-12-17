using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Health), typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerAttack), typeof(PlayerDash))]

public class PlayerSerum : MonoBehaviour
{
    [Header("Serum")]
    [SerializeField] private int startCharges = 2;
    [SerializeField] private int maxCharges = 5;
    [SerializeField] private float healAmount = 40f;

    [Header("Drinking")]
    [SerializeField] private float drinkDuration = 0.9f;
    [Tooltip("Sekundy od startu, w których dochodzi leczenie i zużycie serum.")]
    [SerializeField] private float healDelay = 0.6f;
    [SerializeField, Range(0f, 1f)] private float moveSpeedMultiplier = 0f;
    [SerializeField] private bool interruptOnHit = false;

    private Health health;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private PlayerDash dash;
    private Stabilizer stabilizer;
    private PlayerAnimator playerAnimator;
    private PlayerControls controls;

    private bool drinking;
    private bool healed;
    private float startTime;

    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;
    public bool IsDrinking => drinking;

    public event System.Action<int, int> ChargesChanged;
    public event System.Action DrinkStarted;
    public event System.Action<bool> DrinkEnded;

    private void Awake()
    {
        health = GetComponent<Health>();
        movement = GetComponent<PlayerMovement>();
        attack = GetComponent<PlayerAttack>();
        dash = GetComponent<PlayerDash>();
        stabilizer = GetComponent<Stabilizer>();
        playerAnimator = GetComponent<PlayerAnimator>();
        controls = new PlayerControls();

        Charges = Mathf.Clamp(startCharges, 0, maxCharges);
    }

    private void OnEnable()
    {
        controls.Player.Enable();
        controls.Player.UseSerum.performed += OnUse;
        health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (controls != null)
        {
            controls.Player.UseSerum.performed -= OnUse;
            controls.Player.Disable();
        }
        if (health != null) health.Damaged -= OnDamaged;
        if (drinking) End();
    }

    private void OnDestroy()
    {
        if (controls != null) controls.Dispose();
    }

    private void OnUse(InputAction.CallbackContext ctx)
    {
        if (!CanDrink()) return;
        Begin();
    }

    private bool CanDrink()
    {
        if (GameState.IsPaused || drinking || Charges <= 0) return false;
        if (health.IsDead || health.Current >= health.Max) return false;
        if (attack.IsAttacking || dash.IsDashing) return false;
        if (stabilizer != null && stabilizer.IsStabilizing) return false;
        return true;
    }

    private void OnDamaged(DamageInfo info)
    {
        if (drinking && interruptOnHit && !healed)
        {
            Debug.Log("Serum: drinking interrupted by a hit");
            End();
        }
    }

    private void Update()
    {
        if (!drinking) return;

        if (health.IsDead || dash.IsDashing)
        {
            End();
            return;
        }

        float elapsed = Time.time - startTime;

        if (!healed && elapsed >= healDelay) ApplyHeal();
        if (elapsed >= drinkDuration) End();
    }

    private void Begin()
    {
        drinking = true;
        healed = false;
        startTime = Time.time;

        movement.SpeedMultiplier = moveSpeedMultiplier;
        movement.RotationLocked = true;
        attack.Blocked = true;
        dash.ActionLocked = true;

        if (playerAnimator != null)
        {
            playerAnimator.LocomotionFrozen = true;
            playerAnimator.PlayDrink(drinkDuration);
        }

        DrinkStarted?.Invoke();
        Debug.Log("Serum: drinking");
    }

    private void ApplyHeal()
    {
        healed = true;
        Charges--;
        health.Heal(healAmount);
        ChargesChanged?.Invoke(Charges, maxCharges);
    }

    private void End()
    {
        drinking = false;

        movement.SpeedMultiplier = 1f;
        movement.RotationLocked = false;
        attack.Blocked = false;
        dash.ActionLocked = false;
        if (playerAnimator != null) playerAnimator.LocomotionFrozen = false;

        DrinkEnded?.Invoke(healed);
    }

    public void AddCharges(int amount)
    {
        Charges = Mathf.Clamp(Charges + amount, 0, maxCharges);
        ChargesChanged?.Invoke(Charges, maxCharges);
    }
}