using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private float blendTime = 0.05f;
    [SerializeField] private float stateBlendTime = 0.1f;

    private Animator animator;
    private Health health;
    private Stabilizer stabilizer;
    private bool dead;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed");
    private static readonly int StabilizingId = Animator.StringToHash("Stabilizing");

    public bool LocomotionFrozen { get; set; }

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<Health>();
        stabilizer = GetComponent<Stabilizer>();
    }

    private void OnEnable()
    {
        moveAction.action.Enable();

        if (health != null) health.Died += OnDied;
        if (stabilizer != null)
        {
            stabilizer.Began += OnStabilizeBegan;
            stabilizer.Ended += OnStabilizeEnded;
        }
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= OnDied;
        if (stabilizer != null)
        {
            stabilizer.Began -= OnStabilizeBegan;
            stabilizer.Ended -= OnStabilizeEnded;
        }
    }

    private void Update()
    {
        float speed = (LocomotionFrozen || dead) ? 0f : moveAction.action.ReadValue<Vector2>().magnitude;
        animator.SetFloat(SpeedId, speed, 0.05f, Time.deltaTime);
    }

    public void PlayLight(int step, float duration) => PlayAction("Light" + step, duration);
    public void PlayHeavy(float duration) => PlayAction("Heavy", duration);
    public void PlayDash(float duration) => PlayAction("Dash", duration);
    public void PlayDrink(float duration) => PlayAction("Serum", duration);

    private void PlayAction(string stateName, float duration)
    {
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, hash)) return;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == stateName && duration > 0f)
            {
                animator.SetFloat(ActionSpeedId, clip.length / duration);
                break;
            }
        }

        animator.CrossFadeInFixedTime(hash, blendTime, 0, 0f);
    }

    private void PlayState(string stateName)
    {
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"PlayerAnimator: no state '{stateName}' in the Animator Controller");
            return;
        }
        animator.CrossFadeInFixedTime(hash, stateBlendTime, 0, 0f);
    }

    private void OnStabilizeBegan()
    {
        if (dead) return;
        LocomotionFrozen = true;
        animator.SetBool(StabilizingId, true);
        PlayState("StabilizeIn");
    }

    private void OnStabilizeEnded(bool success)
    {
        if (dead) return;
        LocomotionFrozen = false;

        if (success)
            PlayState("StabilizeOut");

        animator.SetBool(StabilizingId, false);
    }

    private void OnDied()
    {
        dead = true;
        LocomotionFrozen = true;
        animator.SetBool(StabilizingId, false);
        PlayState("Death");
    }
}