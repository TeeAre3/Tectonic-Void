using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class PlatformEdges : MonoBehaviour
{
    [SerializeField] private float tileSize = 4f;
    [SerializeField] private float surfaceOffset = 0.01f;

    [Tooltip("Order: North (+Z), East (+X), South (-Z), West (-X)")]
    [SerializeField] private Material[] edgeMaterials = new Material[4];
    [SerializeField] private Material topMaterial;
    [SerializeField] private Material sideMaterial;

    private static readonly Vector3[] Directions =
    {
        Vector3.forward, Vector3.right, Vector3.back, Vector3.left
    };

    private static readonly string[] DirectionNames = { "North", "East", "South", "West" };

    private void Awake()
    {
        Build();
    }

    private void Build()
    {
        BoxCollider[] tiles = GetComponentsInChildren<BoxCollider>();
        List<Vector3> centers = new List<Vector3>();
        List<float> topHeights = new List<float>();

        foreach(BoxCollider tile in tiles)
        {
            Vector3 local = transform.InverseTransformPoint(tile.transform.position);
            float halfHeight = tile.size.y * tile.transform.lossyScale.y * 0.5f;

            centers.Add(local);
            topHeights.Add(local.y + halfHeight);

            MeshRenderer tileRenderer = tile.GetComponent<MeshRenderer>();
            if(tileRenderer != null && sideMaterial != null)
            {
                tileRenderer.sharedMaterial = sideMaterial;
            } 
        }

        for(int i = 0; i < centers.Count; i++)
        {
            if(topMaterial != null)
            {
                SpawnQuad("Top", centers[i], topHeights[i] + 0.005f, topMaterial);
            }

            for(int d = 0; d < Directions.Length; d++)
            {
                if (HasNeighbour(centers, centers[i], Directions[d])) continue;
                if (edgeMaterials[d] == null) continue;

                SpawnQuad("Edge_" + DirectionNames[d], centers[i], topHeights[i] + surfaceOffset, edgeMaterials[d]);
            }
        }
    }

    private bool HasNeighbour(List<Vector3> centers, Vector3 center, Vector3 direction)
    {
        Vector3 expected = center + direction * tileSize;

        foreach(Vector3 other in centers)
        {
            Vector3 diff = other - expected;
            diff.y = 0f;

            if (diff.sqrMagnitude < 0.01) return true;
        }

        return false;
    }

    private void SpawnQuad(string quadName, Vector3 center, float y, Material material)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = quadName;

        Destroy(quad.GetComponent<Collider>());

        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = new Vector3(center.x, y, center.z);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(tileSize, tileSize, 1f);

        MeshRenderer meshRenderer = quad.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }
}
