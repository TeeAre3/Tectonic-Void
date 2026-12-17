using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private float blendTime = 0.05f;
    private Animator animator;
    private PlayerDeath death;
    private bool dead;
    public bool LocomotionFrozen { get; set; }

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        death = GetComponent<PlayerDeath>();
    }

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed");

    private void OnEnable()
    {
        moveAction.action.Enable();
        if (death != null) death.Died += OnDied;
    }

    private void OnDisable()
    {
        if (death != null) death.Died -= OnDied;
    }

    private void OnDied()
    {
        dead = true;
        animator.SetFloat(SpeedId, 0f);
    }

    private void Update()
    {
        float speed = LocomotionFrozen ? 0f : moveAction.action.ReadValue<Vector2>().magnitude;
        animator.SetFloat(SpeedId, speed, 0.05f, Time.deltaTime);
    }

    public void PlayDrink(float duration) => PlayAction("Drink", duration);
    public void PlayLight(int step, float duration) => PlayAction("Light" + step, duration);
    public void PlayHeavy(float duration) => PlayAction("Heavy", duration);
    public void PlayDash(float duration) => PlayAction("Dash", duration);

    private void PlayAction(string stateName, float duration)
    {
        if (!animator.HasState(0, Animator.StringToHash(stateName))) return;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == stateName && duration > 0f)
            {
                animator.SetFloat(ActionSpeedId, clip.length / duration);
                break;
            }
        }

        animator.CrossFadeInFixedTime(stateName, blendTime, 0, 0f);
    }
}