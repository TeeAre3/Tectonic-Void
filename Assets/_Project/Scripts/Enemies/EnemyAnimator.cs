using UnityEngine;

[RequireComponent(typeof(EnemyAttack))]
public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float impactTime = 0.55f;
    [SerializeField] private string attackState = "Attack";
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string speedParameter = "ActionSpeed";
    [SerializeField] private float blendTime = 0.05f;

    private EnemyAttack enemyAttack;
    private int speedId;

    private void Awake()
    {
        enemyAttack = GetComponent<EnemyAttack>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        speedId = Animator.StringToHash(speedParameter);
    }

    private void OnEnable()
    {
        enemyAttack.WindupStarted += OnWindupStarted;
        enemyAttack.Interrupted += OnInterrupted;
    }

    private void OnDisable()
    {
        enemyAttack.WindupStarted -= OnWindupStarted;
        enemyAttack.Interrupted -= OnInterrupted;
    }

    private void OnWindupStarted()
    {
        AttackData data = enemyAttack.Attack;
        if (animator == null || data == null) return;

        float speed = data.windup > 0f ? impactTime / data.windup : 1f;
        animator.SetFloat(speedId, speed);
        animator.CrossFadeInFixedTime(attackState, blendTime, 0, 0f);
    }

    private void OnInterrupted()
    {
        if (animator == null) return;
        animator.SetFloat(speedId, 1f);
        animator.CrossFadeInFixedTime(idleState, blendTime, 0, 0f);
    }
}