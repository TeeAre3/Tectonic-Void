using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(StrainMeter), typeof(EdgeGuard), typeof(PlatformRider))]
public class CorruptionBurst : MonoBehaviour
{
    [Header("Tentacle edges (placeholder)")]
    [SerializeField] private GameObject edgePrefab;
    [SerializeField] private float edgeDepth = 0.6f;
    [SerializeField] private float edgeHeight = 1.5f;

    private StrainMeter meter;
    private EdgeGuard edgeGuard;
    private PlatformRider rider;
    private PlayerDash dash;
    private Platform corrupted;
    private readonly List<GameObject> edges = new List<GameObject>();

    public bool IsActive => corrupted != null;
    public Platform CorruptedPlatform => corrupted;
    public bool IsPlayerTrapped => corrupted != null && rider.CurrentPlatform == corrupted;

    private void Awake()
    {
        meter = GetComponent<StrainMeter>();
        edgeGuard = GetComponent<EdgeGuard>();
        rider = GetComponent<PlatformRider>();
        dash = GetComponent<PlayerDash>();
    }

    private void OnEnable() => meter.Overloaded += OnOverloaded;
    private void OnDisable() => meter.Overloaded -= OnOverloaded;

    private void Update()
    {
        if (dash != null) dash.Blocked = IsPlayerTrapped;
    }

    private void OnOverloaded(Platform platform)
    {
        corrupted = platform;
        platform.Locked = true;
        edgeGuard.RestrictTo = platform;

        if (edgePrefab == null)
            Debug.LogWarning("CorruptionBurst: No EdgePrefab, platform is blocked without tentacles");
        else
            BuildEdges(platform);

        Debug.Log($"Corruption burst on {platform.name}");
    }

    public void Clear(float strainAfter = 0f)
    {
        if (corrupted != null) corrupted.Locked = false;
        corrupted = null;
        edgeGuard.RestrictTo = null;
        if (dash != null) dash.Blocked = false;

        foreach (GameObject e in edges)
            if (e != null) Destroy(e);
        edges.Clear();

        meter.ResetStrain(strainAfter);
    }

    [ContextMenu("Clear corruption (debug)")]
    private void DebugClear() => Clear();

    private void BuildEdges(Platform platform)
    {
        Transform root = platform.transform;
        BoxCollider[] tiles = System.Array.FindAll(
            platform.GetComponentsInChildren<BoxCollider>(), c => !c.isTrigger);

        int n = tiles.Length;
        Vector3[] centers = new Vector3[n];
        Vector3[] halves = new Vector3[n];

        for (int i = 0; i < n; i++)
        {
            Transform t = tiles[i].transform;
            centers[i] = t.TransformPoint(tiles[i].center) - root.position;
            halves[i] = Vector3.Scale(tiles[i].size, t.lossyScale) * 0.5f;
        }

        Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        for (int i = 0; i < n; i++)
        {
            foreach (Vector3 d in dirs)
            {
                bool alongX = Mathf.Abs(d.x) > 0f;
                float halfInDir = alongX ? halves[i].x : halves[i].z;
                Vector3 probe = centers[i] + d * (halfInDir + 0.1f);

                if (IsCovered(probe, i, centers, halves)) continue;

                SpawnEdge(root, centers[i], halves[i], d, alongX);
            }
        }
    }

    private static bool IsCovered(Vector3 p, int self, Vector3[] centers, Vector3[] halves)
    {
        for (int j = 0; j < centers.Length; j++)
        {
            if (j == self) continue;
            if (Mathf.Abs(p.x - centers[j].x) <= halves[j].x &&
                Mathf.Abs(p.z - centers[j].z) <= halves[j].z) return true;
        }
        return false;
    }

    private void SpawnEdge(Transform root, Vector3 center, Vector3 half, Vector3 dir, bool alongX)
    {
        float halfInDir = alongX ? half.x : half.z;
        float length = alongX ? half.z * 2f : half.x * 2f;

        Vector3 pos = center + dir * (halfInDir - edgeDepth * 0.5f);
        pos.y = center.y + half.y + edgeHeight * 0.5f;

        Vector3 scale = alongX
            ? new Vector3(edgeDepth, edgeHeight, length)
            : new Vector3(length, edgeHeight, edgeDepth);

        GameObject edge = Instantiate(edgePrefab);
        edge.transform.position = root.position + pos;
        edge.transform.rotation = Quaternion.identity;
        edge.transform.localScale = scale;
        edge.transform.SetParent(root, true);
        edges.Add(edge);
    }
}