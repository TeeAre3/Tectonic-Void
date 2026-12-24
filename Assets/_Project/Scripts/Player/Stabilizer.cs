using UnityEngine;
using UnityEngine.InputSystem;

public enum StabilizeDir { Up, Down, Left, Right }

[RequireComponent(typeof(CorruptionBurst), typeof(StrainMeter))]
public class Stabilizer : MonoBehaviour
{
    [Header("Ritual")]
    [SerializeField] private int sequenceLength = 5;
    [SerializeField] private float wrongInputLockout = 0.25f;
    [SerializeField] private bool interruptOnHit = false;

    [Header("After stabilization")]
    [SerializeField, Range(0f, 1f)] private float strainAfterFraction = 0.5f;

    [Header("Outro")]
    [SerializeField] private float outroDuration = 0.6f;

    private bool outro;
    private float outroEndTime;

    private CorruptionBurst burst;
    private StrainMeter meter;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private PlayerDash dash;
    private Health health;
    private Rigidbody rb;
    private PlayerControls controls;
    private PlayerSerum serum;

    private StabilizeDir[] sequence;
    private int index;
    private bool stabilizing;
    private bool inputArmed;
    private bool hintShown;
    private float lockoutUntil;

    public bool IsStabilizing => stabilizing || outro;

    public event System.Action<bool> HintChanged;
    public event System.Action<StabilizeDir[]> SequenceStarted;
    public event System.Action<int> ProgressChanged; 
    public event System.Action WrongInput;
    public event System.Action Began;
    public event System.Action<bool> Ended;

    private void Awake()
    {
        burst = GetComponent<CorruptionBurst>();
        meter = GetComponent<StrainMeter>();
        movement = GetComponent<PlayerMovement>();
        attack = GetComponent<PlayerAttack>();
        dash = GetComponent<PlayerDash>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody>();
        controls = new PlayerControls();
        serum = GetComponent<PlayerSerum>();
    }

    private void OnEnable()
    {
        controls.Player.Enable();
        controls.Player.Stabilize.performed += OnStabilize;
        health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (controls != null)
        {
            controls.Player.Stabilize.performed -= OnStabilize;
            controls.Player.Disable();
        }
        if (health != null) health.Damaged -= OnDamaged;
        if (stabilizing) End(false);
        else if (outro) EndOutro();
    }

    private void OnDestroy()
    {
        if (controls != null) controls.Dispose();
    }

    private void OnStabilize(InputAction.CallbackContext ctx)
    {
        if (GameState.IsPaused) return;
        if (stabilizing) return;
        if (!burst.IsPlayerTrapped) return;
        if (burst.CorruptedPlatform.IsMoving) return;
        if (attack.IsAttacking || dash.IsDashing) return;
        if (serum != null && serum.IsDrinking) return;

        Begin();
    }

    private void OnDamaged(DamageInfo info)
    {
        if (stabilizing && interruptOnHit)
        {
            Debug.Log("Stabilization interrupted by a hit");
            End(false);
        }
    }

    private void Update()
    {
        if (outro && Time.time >= outroEndTime) EndOutro();
        if (GameState.IsPaused) return;
        if (!stabilizing)
        {
            bool hint = burst.IsPlayerTrapped;
            if (hint != hintShown)
            {
                hintShown = hint;
                HintChanged?.Invoke(hint);
            }
            return;
        }

        if (!burst.IsPlayerTrapped)
        {
            End(false);
            return;
        }

        Vector2 v = controls.Player.PlatformMove.ReadValue<Vector2>();
        float mag = v.magnitude;

        if (mag < 0.3f) { inputArmed = true; return; }
        if (!inputArmed || mag < 0.6f || Time.time < lockoutUntil) return;

        inputArmed = false;
        StabilizeDir pressed = Mathf.Abs(v.x) >= Mathf.Abs(v.y)
            ? (v.x > 0f ? StabilizeDir.Right : StabilizeDir.Left)
            : (v.y > 0f ? StabilizeDir.Up : StabilizeDir.Down);

        HandleInput(pressed);
    }

    private void Begin()
    {
        sequence = new StabilizeDir[sequenceLength];
        for (int i = 0; i < sequence.Length; i++)
            sequence[i] = (StabilizeDir)Random.Range(0, 4);

        index = 0;
        stabilizing = true;
        inputArmed = false;
        lockoutUntil = 0f;

        movement.MovementLocked = true;
        movement.RotationLocked = true;
        attack.Blocked = true;

        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(0f, v.y, 0f);
        movement.ResetExternalVelocity();

        Began?.Invoke();
        SequenceStarted?.Invoke(sequence);
        ProgressChanged?.Invoke(0);
        Debug.Log("Stabilization started");
    }

    private void HandleInput(StabilizeDir pressed)
    {
        if (pressed == sequence[index])
        {
            index++;
            ProgressChanged?.Invoke(index);
            if (index >= sequence.Length) Complete();
        }
        else
        {
            index = 0;
            lockoutUntil = Time.time + wrongInputLockout;
            ProgressChanged?.Invoke(0);
            WrongInput?.Invoke();
            Debug.Log("Stabilization: wrong input, sequence reset");
        }
    }

    private void Complete()
    {
        stabilizing = false;
        hintShown = false;

        HintChanged?.Invoke(false);
        Ended?.Invoke(true);
        burst.Clear(meter.Max * strainAfterFraction);
        Debug.Log("Stabilization complete");

        outro = true;
        outroEndTime = Time.time + outroDuration;
        movement.MovementLocked = false;
        movement.SpeedMultiplier = 0f;
        dash.ActionLocked = true;
    }

    private void EndOutro()
    {
        outro = false;

        movement.SpeedMultiplier = 1f;
        movement.RotationLocked = false;
        attack.Blocked = false;
        dash.ActionLocked = false;
    }

    private void End(bool success)
    {
        stabilizing = false;
        hintShown = false;

        movement.MovementLocked = false;
        movement.RotationLocked = false;
        attack.Blocked = false;

        HintChanged?.Invoke(false);
        Ended?.Invoke(success);
    }
}