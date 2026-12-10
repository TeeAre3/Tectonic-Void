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

    private Rigidbody body;
    private PlatformRider rider;
    private EnemyAttack attack;
    private Health health;

    public bool CanReachTarget { get; private set; }
    public Transform Target => target;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        rider = GetComponent<PlatformRider>();
        attack = GetComponent<EnemyAttack>();
        health = GetComponent<Health>();
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
    }

    [System.Obsolete]
    private void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = Vector3.zero;
        CanReachTarget = false;

        bool dead = health != null && health.IsDead;

        if (!dead && target != null && InRange() &&
            TileGraph.Instance.TryGetNext(body.position, out Vector3 waypoint, out bool arrived))
        {
            CanReachTarget = true;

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
            horizontal.x + platformVelocity.x,
            velocity.y,
            horizontal.z + platformVelocity.z);
    }

    private bool InRange()
    {
        Vector3 d = target.position - body.position;
        d.y = 0f;
        return d.magnitude <= detectionRange;
    }
}