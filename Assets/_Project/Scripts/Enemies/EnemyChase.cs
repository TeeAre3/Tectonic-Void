using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyChase : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private float detectionRange = 20f;
    [SerializeField] private float stopDistance = 1.5f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float bodyRadius = 0.3f;

    private Rigidbody body;
    private PlatformRider rider;
    private EnemyAttack attack;
    private Health health;
    private Animator animator;
    private KnockbackReceiver knockback;

    public bool CanReachTarget { get; private set; }
    public Transform Target => target;
    private Vector3 debugWaypoint;
    private int debugState;
    private Health targetHealth;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        rider = GetComponent<PlatformRider>();
        attack = GetComponent<EnemyAttack>();
        health = GetComponent<Health>();
        animator = GetComponent<Animator>();
        knockback = GetComponent<KnockbackReceiver>();
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
        if (target != null) targetHealth = target.GetComponent<Health>();
    }

    [System.Obsolete]
    private void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = Vector3.zero;
        CanReachTarget = false;
        debugState = 0;

        bool dead = health != null && health.IsDead;
        bool staggered = knockback != null && knockback.IsStaggered;
        Vector3 kb = knockback != null ? knockback.Velocity : Vector3.zero;
        bool targetDead = targetHealth != null && targetHealth.IsDead;

        if (!dead && !staggered && !targetDead && target != null && InRange() && 
            TileGraph.Instance.TryGetNext(body.position, bodyRadius, out Vector3 waypoint, out bool arrived))
        {
            CanReachTarget = true;
            debugWaypoint = waypoint;
            debugState = arrived ? 2 : 1;

            Vector3 toWaypoint = waypoint - body.position;
            toWaypoint.y = 0f;
            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;

            bool busy = attack != null && attack.IsAttacking;
            bool closeEnough = arrived && toTarget.magnitude <= stopDistance;

            if (!busy && !closeEnough && toWaypoint.sqrMagnitude > 0.0001f)
                horizontal = toWaypoint.normalized * moveSpeed;

            Vector3 look = (arrived || busy) ? toTarget : toWaypoint;
            if (look.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(
                    body.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));
            }
        }

        Vector3 platformVelocity = rider != null ? rider.PlatformVelocity : Vector3.zero;
        platformVelocity.y = 0f;

        body.linearVelocity = new Vector3(
            horizontal.x + platformVelocity.x + kb.x,
            velocity.y,
            horizontal.z + platformVelocity.z + kb.z);

        if(animator != null)
        {
            animator.SetBool("IsMoving", horizontal.sqrMagnitude > 0.01f);
        }
    }

    private bool InRange()
    {
        Vector3 d = target.position - body.position;
        d.y = 0f;
        return d.magnitude <= detectionRange;
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = debugState == 0 ? Color.red : debugState == 1 ? Color.green : Color.yellow;
        Vector3 from = transform.position + Vector3.up * 1f;
        Gizmos.DrawWireSphere(from, 0.25f);
        if (debugState != 0) Gizmos.DrawLine(from, debugWaypoint + Vector3.up * 1f);
    }
}