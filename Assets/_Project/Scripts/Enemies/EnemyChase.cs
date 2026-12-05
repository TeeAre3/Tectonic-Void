using UnityEditor.Experimental.GraphView;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyChase : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float stopDistance = 1.8f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float turnSpeed = 360f;

    [Header("Edge Detection")]
    [SerializeField] private LayerMask platformLayer;
    [SerializeField] private float edgeCheckDistance = 1.2f;
    [SerializeField] private float edgeCheckDepth = 2f;

    private Rigidbody body;
    private PlatformRider rider;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        rider = GetComponent<PlatformRider>();
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if(player != null)
            {
                target = player.transform;
            }
        }
    }

    private void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = Vector3.zero;

        if(target != null && ShouldChase())
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;

            if(toTarget.magnitude > stopDistance)
            {
                Vector3 direction = toTarget.normalized;
                Vector3 walkDirection = GetWalkableDirection(direction);

                horizontal = walkDirection * moveSpeed;

                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(
                    body.rotation,
                    targetRotation,
                    turnSpeed * Time.fixedDeltaTime));
            }
        }

        Vector3 platformVelocity = Vector3.zero;

        if(rider != null && rider.CurrentPlatform != null)
        {
            platformVelocity = rider.CurrentPlatform.Velocity;
        }

        body.linearVelocity = new Vector3(
            horizontal.x + platformVelocity.x,
            velocity.y,
            horizontal.z + platformVelocity.z);
    }

    private bool ShouldChase()
    {
        if (rider != null && rider.CurrentPlatform == null) return false;

        float distance = Vector3.Distance(transform.position, target.position);
        return distance <= detectionRange;
    }
    private bool HasGroundAhead(Vector3 direction)
    {
        Vector3 center = transform.position + Vector3.up * 0.5f + direction * edgeCheckDistance;
        Vector3 side = Vector3.Cross(Vector3.up, direction) * 0.3f;

        return HasGroundAt(center)
            && HasGroundAt(center + side)
            && HasGroundAt(center - side);
    }

    private bool HasGroundAt(Vector3 origin)
    {
        return Physics.Raycast(origin, Vector3.down, edgeCheckDepth, platformLayer, QueryTriggerInteraction.Ignore);
    }

    private Vector3 GetWalkableDirection(Vector3 direction)
    {
        if (HasGroundAhead(direction)) return direction;

        Vector3 alongX = new Vector3(Mathf.Sign(direction.x), 0f, 0f);
        Vector3 alongZ = new Vector3(0f, 0f, Mathf.Sign(direction.z));

        bool preferX = Mathf.Abs(direction.x) >= Mathf.Abs(direction.z);
        Vector3 first = preferX ? alongX : alongZ;
        Vector3 second = preferX ? alongZ : alongX;
        float firstAmount = preferX ? Mathf.Abs(direction.x) : Mathf.Abs(direction.z);
        float secondAmount = preferX ? Mathf.Abs(direction.z) : Mathf.Abs(direction.x);

        if (firstAmount > 0.1f && HasGroundAhead(first)) return first;
        if (secondAmount > 0.1f && HasGroundAhead(second)) return second;

        return Vector3.zero;
    }
}
