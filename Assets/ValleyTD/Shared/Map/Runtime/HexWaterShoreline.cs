using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One-time grid-derived distance mask. No mesh changes or per-frame work.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
public sealed class HexWaterShoreline : MonoBehaviour
{
    const float DistanceRange = 2f;
    Texture2D mask;
    MaterialPropertyBlock properties;
    struct Edge { public Vector2 a, b; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
    }

    static void SceneLoaded(Scene scene, LoadSceneMode mode) => AttachInScene(scene);

    public static void AttachInScene(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.GetComponent<WaterSurface>()!=null)continue;
                var material = renderer.sharedMaterial;
                if (!material || !material.shader || material.shader.name != "Tower Defense/Flowing River") continue;
                if (!FindMap(renderer)) continue;
                if (!renderer.TryGetComponent<HexWaterShoreline>(out var shoreline))
                {
                    shoreline = renderer.gameObject.AddComponent<HexWaterShoreline>();
                    // Derived data only: never serialize this auto-attached component into a scene.
                    shoreline.hideFlags = HideFlags.DontSave;
                }
            }
    }

    void OnEnable() => Rebuild();
    void OnDisable() => Clear();

    static HexMap FindMap(MeshRenderer renderer)
    {
        var parent = renderer.GetComponentInParent<HexMap>();
        if (parent) return parent;
        // The older RiverBuilder puts its surface outside the map hierarchy.
        // Only infer that association when the scene has a single map.
        HexMap single = null;
        foreach (var root in renderer.gameObject.scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<HexMap>(true))
            {
                if (single) return null;
                single = map;
            }
        return single;
    }

    [ContextMenu("Rebuild grid shoreline mask")]
    public void Rebuild()
    {
        Clear();
        var map = FindMap(GetComponent<MeshRenderer>());
        if (!map) return;
        var tiles = map.GetComponentsInChildren<HexTile>(true);
        var edges = new List<Edge>();
        foreach (var tile in tiles)
        {
            if (!tile.IsRiver) continue;
            for (int side = 0; side < 6; side++)
            {
                float a = side * Mathf.PI / 3, b = (side + 1) * Mathf.PI / 3;
                Vector3 ca = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 cb = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Vector3 neighbour = tile.transform.TransformPoint(ca + cb);
                HexTile land = null;
                foreach (var candidate in tiles)
                {
                    Vector3 delta = candidate.transform.position - neighbour;
                    if (delta.x * delta.x + delta.z * delta.z < .001f) { land = candidate; break; }
                }
                // An absent neighbour is an open map edge. A crossing remains water under its bridge.
                if (!land || land.IsRiver) continue;
                Vector3 wa = tile.transform.TransformPoint(ca), wb = tile.transform.TransformPoint(cb);
                edges.Add(new Edge { a = new Vector2(wa.x, wa.z), b = new Vector2(wb.x, wb.z) });
            }
        }
        var renderer = GetComponent<MeshRenderer>();
        Bounds bounds = renderer.bounds;
        float width = Mathf.Max(bounds.size.x, .01f), height = Mathf.Max(bounds.size.z, .01f);
        // Roughly 32 pixels per world unit, bounded for the small gameplay boards.
        int nx = Mathf.Clamp(Mathf.CeilToInt(width * 32), 32, 1024);
        int ny = Mathf.Clamp(Mathf.CeilToInt(height * 32), 32, 1024);
        var distances = new float[nx * ny];
        for (int i = 0; i < distances.Length; i++) distances[i] = DistanceRange;
        // Rasterize only each edge's nearby rectangle, rather than all edges at every pixel.
        foreach (var edge in edges)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(edge.a.x, edge.b.x) - DistanceRange - bounds.min.x) / width * nx), 0, nx - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(edge.a.x, edge.b.x) + DistanceRange - bounds.min.x) / width * nx), 0, nx - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(edge.a.y, edge.b.y) - DistanceRange - bounds.min.z) / height * ny), 0, ny - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(edge.a.y, edge.b.y) + DistanceRange - bounds.min.z) / height * ny), 0, ny - 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(bounds.min.x + (x + .5f) / nx * width, bounds.min.z + (y + .5f) / ny * height);
                int index = y * nx + x;
                distances[index] = Mathf.Min(distances[index], SegmentDistance(p, edge.a, edge.b));
            }
        }
        var pixels = new byte[distances.Length];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)Mathf.RoundToInt(distances[i] / DistanceRange * 255);
        mask = new Texture2D(nx, ny, TextureFormat.R8, false, true)
        {
            name = "Hex water land-distance mask", hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        mask.LoadRawTextureData(pixels); mask.Apply(false, true);
        if (properties == null) properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetTexture("_ShoreMask", mask);
        properties.SetVector("_ShoreBounds", new Vector4(bounds.min.x, bounds.min.z, 1 / width, 1 / height));
        properties.SetFloat("_ShoreDistanceRange", DistanceRange);
        renderer.SetPropertyBlock(properties);
    }

    internal static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 edge = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / Mathf.Max(edge.sqrMagnitude, .000001f));
        return Vector2.Distance(p, a + edge * t);
    }

    void Clear()
    {
        if (!mask) return;
        var renderer = GetComponent<MeshRenderer>();
        if (renderer)
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetTexture("_ShoreMask", Texture2D.whiteTexture);
            renderer.SetPropertyBlock(properties);
        }
        if (Application.isPlaying) Destroy(mask); else DestroyImmediate(mask);
        mask = null;
    }
}
