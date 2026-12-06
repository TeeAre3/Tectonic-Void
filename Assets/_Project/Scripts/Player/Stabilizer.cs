using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CorruptionBurst), typeof(StrainMeter))]
public class Stabilizer : MonoBehaviour
{
    private enum Dir { Up, Down, Left, Right }

    [Header("Ritual")]
    [SerializeField] private int sequenceLength = 5;
    [SerializeField] private float wrongInputLockout = 0.25f;
    [SerializeField] private bool interruptOnHit = false;

    [Header("After stabilization")]
    [SerializeField, Range(0f, 1f)] private float strainAfterFraction = 0.5f;

    private CorruptionBurst burst;
    private StrainMeter meter;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private PlayerDash dash;
    private Health health;
    private Rigidbody rb;
    private PlayerControls controls;

    private Dir[] sequence;
    private int index;
    private bool stabilizing;
    private bool inputArmed;
    private bool hintShown;
    private float lockoutUntil;

    public bool IsStabilizing => stabilizing;

    public event System.Action<string> PromptChanged;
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
    }

    private void OnDestroy()
    {
        if (controls != null) controls.Dispose();
    }

    private void OnStabilize(InputAction.CallbackContext ctx)
    {
        if (stabilizing) return;
        if (!burst.IsPlayerTrapped) return;
        if (burst.CorruptedPlatform.IsMoving) return;
        if (attack.IsAttacking || dash.IsDashing) return;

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
        if (!stabilizing)
        {
            bool hint = burst.IsPlayerTrapped;
            if (hint != hintShown)
            {
                hintShown = hint;
                Publish(hint ? "STABILIZE: [R] / [Y]" : "");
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
        Dir pressed = Mathf.Abs(v.x) >= Mathf.Abs(v.y)
            ? (v.x > 0f ? Dir.Right : Dir.Left)
            : (v.y > 0f ? Dir.Up : Dir.Down);

        HandleInput(pressed);
    }

    private void Begin()
    {
        sequence = new Dir[sequenceLength];
        for (int i = 0; i < sequence.Length; i++)
            sequence[i] = (Dir)Random.Range(0, 4);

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
        UpdatePrompt();
        Debug.Log("Stabilization started");
    }

    private void HandleInput(Dir pressed)
    {
        if (pressed == sequence[index])
        {
            index++;
            if (index >= sequence.Length)
            {
                Complete();
                return;
            }
        }
        else
        {
            index = 0;
            lockoutUntil = Time.time + wrongInputLockout;
            Debug.Log("Stabilization: wrong input, sequence reset");
        }

        UpdatePrompt();
    }

    private void Complete()
    {
        End(true);
        burst.Clear(meter.Max * strainAfterFraction);
        Debug.Log("Stabilization complete");
    }

    private void End(bool success)
    {
        stabilizing = false;
        hintShown = false;

        movement.MovementLocked = false;
        movement.RotationLocked = false;
        attack.Blocked = false;

        Publish("");
        Ended?.Invoke(success);
    }

    private void UpdatePrompt()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < sequence.Length; i++)
        {
            string glyph = sequence[i] switch
            {
                Dir.Up => "^",
                Dir.Down => "v",
                Dir.Left => "<",
                _ => ">"
            };
            string color = i < index ? "#55ff55" : i == index ? "#ffee33" : "#ffffff";
            sb.Append($"<color={color}>{glyph}</color>  ");
        }
        Publish(sb.ToString());
    }

    private void Publish(string text) => PromptChanged?.Invoke(text);
}