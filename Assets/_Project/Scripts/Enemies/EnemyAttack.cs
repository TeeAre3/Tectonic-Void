using UnityEngine;

[RequireComponent(typeof(EnemyChase))]
public class EnemyAttack : MonoBehaviour
{
    private enum Phase { Idle, Windup, Active, Recovery }

    [SerializeField] private AttackData attack;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float cooldown = 0.8f;
    [SerializeField] private float hitboxHeightOffset = 0.5f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private float interruptDamage = 12f;

    private EnemyChase chase;
    private Health ownHealth;
    private Phase phase = Phase.Idle;
    private float phaseEnd;
    private float nextAttackTime;
    private bool hitDealt;
    private Animator animator;

    public bool IsAttacking => phase != Phase.Idle;
    public AttackData Attack => attack;

    public event System.Action WindupStarted;
    public event System.Action HitLanded;
    public event System.Action Interrupted;

    private void OnEnable()
    {
        if (ownHealth != null) ownHealth.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (ownHealth != null) ownHealth.Damaged -= OnDamaged;
    }

    private void OnDamaged(DamageInfo info)
    {
        if (phase == Phase.Windup && info.Amount >= interruptDamage)
        {
            phase = Phase.Idle;
            nextAttackTime = Time.time + cooldown;
            Interrupted?.Invoke();
        }
    }

    private void Awake()
    {
        chase = GetComponent<EnemyChase>();
        ownHealth = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>();
    }

    private void FixedUpdate()
    {
        if (attack == null) return;

        if (ownHealth != null && ownHealth.IsDead)
        {
            phase = Phase.Idle;
            return;
        }

        switch (phase)
        {
            case Phase.Idle:
                if (CanStart()) Begin();
                break;

            case Phase.Windup:
                if (Time.time >= phaseEnd) Enter(Phase.Active, attack.active);
                break;

            case Phase.Active:
                if (!hitDealt) DealDamage();
                if (Time.time >= phaseEnd) Enter(Phase.Recovery, attack.recovery);
                break;

            case Phase.Recovery:
                if (Time.time >= phaseEnd)
                {
                    phase = Phase.Idle;
                    nextAttackTime = Time.time + cooldown;
                }
                break;
        }

    }

    private bool CanStart()
    {
        if (Time.time < nextAttackTime) return false;
        if (!chase.CanReachTarget || chase.Target == null) return false;

        Vector3 d = chase.Target.position - transform.position;
        d.y = 0f;
        return d.magnitude <= attackRange;
    }

    private void Begin()
    {
        hitDealt = false;
        WindupStarted?.Invoke();

        if(animator != null)
        {
            animator.SetTrigger("Attack");
        }

        Enter(Phase.Windup, attack.windup);
    }

    private void Enter(Phase next, float duration)
    {
        phase = next;
        phaseEnd = Time.time + duration;
    }

    private void DealDamage()
    {
        Vector3 forward = transform.forward;
        Vector3 center = transform.position + forward * (attack.range * 0.5f)
                       + Vector3.up * hitboxHeightOffset;
        Vector3 halfExtents = new Vector3(attack.width * 0.5f, attack.height * 0.5f, attack.range * 0.5f);

        Collider[] hits = Physics.OverlapBox(center, halfExtents, transform.rotation,
                                             hitMask, QueryTriggerInteraction.Ignore);

        foreach (Collider col in hits)
        {
            Health health = col.GetComponentInParent<Health>();
            if (health == null || !health.CompareTag("Player")) continue;

            hitDealt = true;

            Vector3 dir = health.transform.position - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : forward;

            if (health.TakeDamage(new DamageInfo(attack.damage, dir, attack.knockbackForce, gameObject)))
                HitLanded?.Invoke();
            return;
        }
    }

    private void OnDrawGizmos()
    {
        if (attack == null || phase == Phase.Idle) return;

        Gizmos.color = phase == Phase.Active ? Color.red
                     : phase == Phase.Windup ? Color.yellow
                     : Color.gray;
        Gizmos.matrix = Matrix4x4.TRS(
            transform.position + transform.forward * (attack.range * 0.5f) + Vector3.up * hitboxHeightOffset,
            transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(attack.width, attack.height, attack.range));
    }
}