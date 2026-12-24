using System.Collections.Generic;
using UnityEngine;

public class TectonicCrush : MonoBehaviour
{
    [Header("Crush Zone")]
    [SerializeField] private float crushDepth = 0.2f;
    [Tooltip("Crush zone height")]
    [SerializeField] private float height = 2f;
    [SerializeField] private LayerMask victimMask = ~0;

    [Header("Effect")]
    [SerializeField] private GameObject effectPrefab;
    [SerializeField] private bool drawGizmos = true;

    [SerializeField] private float minTravelCells = 3f;

    private struct Seam
    {
        public Vector3 center;
        public Vector3 halfExtents;
        public float time;
    }

    private readonly List<BoxCollider> contacts = new List<BoxCollider>();
    private readonly List<Seam> pending = new List<Seam>();
    private readonly List<Seam> shown = new List<Seam>();
    private readonly HashSet<Crushable> victims = new HashSet<Crushable>();
    private float shownUntil;

    private void OnEnable() => Platform.Docked += OnDocked;
    private void OnDisable() => Platform.Docked -= OnDocked;

    private void OnDocked(Platform platform, Vector3 dir)
    {
        float needed = minTravelCells * platform.StepSize;
        if (platform.RunDistance <= needed + 0.05f)
        {
            return;
        }

        platform.GetContactTiles(dir, contacts);
        bool alongX = Mathf.Abs(dir.x) > 0.5f;

        foreach (BoxCollider tile in contacts)
        {
            Transform t = tile.transform;
            Vector3 ext = tile.bounds.extents;
            Vector3 center = platform.LogicalPosition + (t.TransformPoint(tile.center) - platform.transform.position);

            float along = alongX ? ext.x : ext.z;
            Vector3 half = alongX
                ? new Vector3(crushDepth, ext.y + height, ext.z)
                : new Vector3(ext.x, ext.y + height, crushDepth);

            pending.Add(new Seam
            {
                center = center + dir * along, 
                halfExtents = half,
                time = Time.fixedTime
            });
        }
    }

    private void FixedUpdate()
    {
        if (pending.Count == 0) return;

        victims.Clear();

        for (int i = pending.Count - 1; i >= 0; i--)
        {
            Seam seam = pending[i];

            if (Time.fixedTime <= seam.time) continue;

            pending.RemoveAt(i);

            if (shown.Count > 32) shown.RemoveAt(0);
            shown.Add(seam);
            shownUntil = Time.time + 2f;

            Collider[] hits = Physics.OverlapBox(
                seam.center, seam.halfExtents, Quaternion.identity,
                victimMask, QueryTriggerInteraction.Ignore);

            foreach (Collider c in hits)
            {
                Crushable crushable = c.GetComponentInParent<Crushable>();
                if (crushable != null) victims.Add(crushable);
            }
        }

        foreach (Crushable victim in victims)
        {
            if (effectPrefab != null)
                Destroy(Instantiate(effectPrefab, victim.transform.position, Quaternion.identity), 3f);

            victim.Crush();
        }
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos || Time.time > shownUntil) return;

        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.7f);
        foreach (Seam s in shown)
            Gizmos.DrawWireCube(s.center, s.halfExtents * 2f);
    }
}