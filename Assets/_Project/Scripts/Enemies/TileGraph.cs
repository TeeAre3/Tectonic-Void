using System.Collections.Generic;
using UnityEngine;

public class TileGraph : MonoBehaviour
{
    private static TileGraph instance;

    [System.Obsolete]
    public static TileGraph Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<TileGraph>();
                if (instance == null)
                    instance = new GameObject("TileGraph").AddComponent<TileGraph>();
            }
            return instance;
        }
    }

    [Header("Graf")]
    [SerializeField] private float rebuildInterval = 0.2f;
    [SerializeField] private float touchTolerance = 0.1f;
    [SerializeField] private float minOverlap = 0.5f;
    [SerializeField] private float tileSnapDistance = 1.0f;
    [SerializeField] private float targetTileHysteresis = 0.4f;

    [Header("Skróty po podłodze")]
    [SerializeField] private float floorSampleStep = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    private struct Link
    {
        public int to;
        public Vector3 portal;
    }

    private readonly List<BoxCollider> tiles = new List<BoxCollider>();
    private readonly List<List<Link>> links = new List<List<Link>>();
    private int[] nextToward = new int[0];
    private Vector3[] portalToward = new Vector3[0];
    private Bounds[] liveBounds = new Bounds[0];
    private double liveBoundsTime = -1.0;
    private int targetTile = -1;
    private Transform target;
    private float nextRebuild;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    [System.Obsolete]
    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) target = player.transform;
        RefreshTiles();
    }

    [System.Obsolete]
    public void RefreshTiles()
    {
        tiles.Clear();
        var seen = new HashSet<BoxCollider>();

        foreach (Platform p in FindObjectsByType<Platform>(FindObjectsSortMode.None))
        {
            foreach (BoxCollider c in p.GetComponentsInChildren<BoxCollider>())
            {
                if (c.isTrigger || !seen.Add(c)) continue;
                tiles.Add(c);
            }
        }
    }

    private void Update()
    {
        if (Time.time < nextRebuild) return;
        nextRebuild = Time.time + rebuildInterval;
        Rebuild();
    }

    public bool TryGetNext(Vector3 position, float bodyRadius, out Vector3 waypoint, out bool arrived)
    {
        waypoint = position;
        arrived = false;

        if (target == null || targetTile < 0) return false;
        EnsureBounds();

        int i = FindTile(position);
        if (i < 0 || i >= nextToward.Length || nextToward[i] < 0) return false;

        float topY = liveBounds[i].max.y;

        if (HasDirectFloor(position, target.position, topY, bodyRadius))
        {
            arrived = true;
            waypoint = target.position;
            return true;
        }

        if (i == targetTile)
        {
            arrived = true;
            waypoint = target.position;
            return true;
        }

        int next = nextToward[i];
        Vector3 portal = portalToward[i];

        if (next != targetTile && next < nextToward.Length && nextToward[next] >= 0)
        {
            Vector3 nextPortal = portalToward[next];
            if (HasDirectFloor(position, nextPortal, topY, bodyRadius))
            {
                waypoint = nextPortal;
                return true;
            }
        }

        Vector3 toPortal = portal - position;
        toPortal.y = 0f;

        if (toPortal.magnitude > 0.35f)
        {
            waypoint = portal;
        }
        else
        {
            Vector3 intoNext = liveBounds[next].center - portal;
            intoNext.y = 0f;
            waypoint = portal + intoNext.normalized * 0.6f;
        }

        return true;
    }

    private bool HasDirectFloor(Vector3 from, Vector3 to, float topY, float radius)
    {
        Vector3 delta = to - from;
        delta.y = 0f;
        float dist = delta.magnitude;
        if (dist < 0.01f) return true;

        Vector3 dir = delta / dist;
        Vector3 side = new Vector3(-dir.z, 0f, dir.x) * radius;
        int steps = Mathf.Max(2, Mathf.CeilToInt(dist / floorSampleStep));

        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps;
            Vector3 p = from + delta * t;

            if (!IsPointOnFloor(p, topY)) return false;

            float along = dist * t;
            if (along > radius && along < dist - radius)
            {
                if (!IsPointOnFloor(p + side, topY)) return false;
                if (!IsPointOnFloor(p - side, topY)) return false;
            }
        }

        return true;
    }

    private bool IsPointOnFloor(Vector3 p, float topY)
    {
        const float seamTolerance = 0.05f;

        for (int i = 0; i < liveBounds.Length; i++)
        {
            Bounds b = liveBounds[i];
            if (Mathf.Abs(b.max.y - topY) > 0.25f) continue;

            float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
            float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);

            if (dx <= seamTolerance && dz <= seamTolerance) return true;
        }

        return false;
    }

    private void RefreshBounds()
    {
        int n = tiles.Count;
        if (liveBounds.Length != n) liveBounds = new Bounds[n];

        for (int i = 0; i < n; i++)
        {
            liveBounds[i] = tiles[i] != null
                ? tiles[i].bounds
                : new Bounds(Vector3.one * 100000f, Vector3.zero);
        }

        liveBoundsTime = Time.fixedTimeAsDouble;
    }

    private void EnsureBounds()
    {
        if (liveBounds.Length != tiles.Count || liveBoundsTime != Time.fixedTimeAsDouble)
            RefreshBounds();
    }

    private void Rebuild()
    {
        tiles.RemoveAll(t => t == null);
        RefreshBounds();
        int n = tiles.Count;

        links.Clear();
        for (int i = 0; i < n; i++) links.Add(new List<Link>());

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (!TryLink(liveBounds[i], liveBounds[j], out Vector3 portal)) continue;
                links[i].Add(new Link { to = j, portal = portal });
                links[j].Add(new Link { to = i, portal = portal });
            }
        }

        if (nextToward.Length != n)
        {
            nextToward = new int[n];
            portalToward = new Vector3[n];
        }
        for (int i = 0; i < n; i++) nextToward[i] = -1;

        int found = target != null ? FindTile(target.position) : -1;
        if (found != targetTile && targetTile >= 0 && targetTile < n && target != null &&
            IsNearTile(target.position, targetTile, targetTileHysteresis))
        {
            found = targetTile;
        }
        targetTile = found;
        if (targetTile < 0) return;

        var queue = new Queue<int>();
        nextToward[targetTile] = targetTile;
        queue.Enqueue(targetTile);

        while (queue.Count > 0)
        {
            int u = queue.Dequeue();
            foreach (Link l in links[u])
            {
                if (nextToward[l.to] != -1) continue;
                nextToward[l.to] = u;
                portalToward[l.to] = l.portal;
                queue.Enqueue(l.to);
            }
        }
    }

    private bool TryLink(Bounds a, Bounds b, out Vector3 portal)
    {
        portal = default;

        float overlapX = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float overlapZ = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
        float gapX = Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x);
        float gapZ = Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z);

        if (Mathf.Abs(gapX) <= touchTolerance && overlapZ >= minOverlap)
        {
            float x = a.center.x < b.center.x ? (a.max.x + b.min.x) * 0.5f : (b.max.x + a.min.x) * 0.5f;
            float z = (Mathf.Max(a.min.z, b.min.z) + Mathf.Min(a.max.z, b.max.z)) * 0.5f;
            portal = new Vector3(x, a.center.y, z);
            return true;
        }

        if (Mathf.Abs(gapZ) <= touchTolerance && overlapX >= minOverlap)
        {
            float z = a.center.z < b.center.z ? (a.max.z + b.min.z) * 0.5f : (b.max.z + a.min.z) * 0.5f;
            float x = (Mathf.Max(a.min.x, b.min.x) + Mathf.Min(a.max.x, b.max.x)) * 0.5f;
            portal = new Vector3(x, a.center.y, z);
            return true;
        }

        return false;
    }

    private int FindTile(Vector3 p)
    {
        int best = -1;
        float bestSqr = tileSnapDistance * tileSnapDistance;

        for (int i = 0; i < liveBounds.Length; i++)
        {
            Bounds b = liveBounds[i];
            if (p.y < b.min.y || p.y > b.max.y + 3f) continue;

            float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
            float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
            float sqr = dx * dx + dz * dz;

            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = i;
            }
        }

        return best;
    }

    private bool IsNearTile(Vector3 p, int idx, float margin)
    {
        Bounds b = liveBounds[idx];
        if (p.y < b.min.y || p.y > b.max.y + 3f) return false;

        return p.x >= b.min.x - margin && p.x <= b.max.x + margin &&
               p.z >= b.min.z - margin && p.z <= b.max.z + margin;
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos || !Application.isPlaying) return;

        int n = Mathf.Min(liveBounds.Length, links.Count);
        for (int i = 0; i < n; i++)
        {
            Vector3 c = liveBounds[i].center + Vector3.up * 1.2f;

            Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
            foreach (Link l in links[i])
                Gizmos.DrawLine(c, l.portal + Vector3.up * 1.2f);

            if (i < nextToward.Length)
            {
                int next = nextToward[i];
                if (next >= 0 && next != i && next < n)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(c, liveBounds[next].center + Vector3.up * 1.2f);
                }
            }
        }
    }
}