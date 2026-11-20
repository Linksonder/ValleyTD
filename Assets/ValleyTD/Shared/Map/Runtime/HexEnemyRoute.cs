using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HexEnemyRoute : MonoBehaviour
{
    private const float WalkableHeight = 1f;
    private const float CornerTrim = 0.42f;
    private const int CornerSegments = 10;
    private static readonly Vector3 MarkerSize = new Vector3(0.4f, 0.06f, 0.4f);
    private static readonly Color SpawnColor = new Color(0.2f, 0.95f, 0.45f);
    private static readonly Color GoalColor = new Color(1f, 0.25f, 0.2f);
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private static readonly Vector2Int[] EvenColumnNeighbours =
    {
        new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
        new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0)
    };

    private static readonly Vector2Int[] OddColumnNeighbours =
    {
        new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0),
        new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1)
    };

    [SerializeField] private HexTile spawnTile;
    [SerializeField] private HexTile goalTile;

    private Transform previewRoot;
    private Material previewMaterial;
    private List<HexTile> activePath;
    public HexTile SpawnTile => spawnTile;
    public HexTile GoalTile => goalTile;

    public bool IsRouteTile(HexTile tile)
    {
        return tile != null && (tile == spawnTile || tile == goalTile ||
            (activePath != null && activePath.Contains(tile)));
    }

    private void OnEnable()
    {
        StartCoroutine(PreviewRoute());
    }

    private IEnumerator PreviewRoute()
    {
        // Hex tiles finish generating their meshes during their first frame.
        yield return null;
        activePath = FindPath();
        if (activePath == null)
        {
            Debug.LogWarning($"No enemy route. Pick two different tiles in the same grid connected by tiles with Height = {WalkableHeight}.", this);
            yield break;
        }
        previewMaterial = Resources.Load<Material>("HexTile/HexRock");
        previewRoot = new GameObject("Route Preview").transform;
        previewRoot.SetParent(transform, false);
        CreateCube("Spawn", MarkerPosition(spawnTile), MarkerSize, SpawnColor);
        CreateCube("Goal", MarkerPosition(goalTile), MarkerSize, GoalColor);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        activePath = null;
        if (previewRoot != null)
        {
            Destroy(previewRoot.gameObject);
            previewRoot = null;
        }
    }

    private void OnDrawGizmos()
    {
        if (Application.IsPlaying(gameObject)) return;
        if (spawnTile != null)
        {
            Gizmos.color = SpawnColor;
            Gizmos.DrawCube(MarkerPosition(spawnTile), MarkerSize);
        }
        if (goalTile != null)
        {
            Gizmos.color = GoalColor;
            Gizmos.DrawCube(MarkerPosition(goalTile), MarkerSize);
        }
    }
    public List<HexTile> FindPath()
    {
        if (spawnTile == null || goalTile == null || spawnTile == goalTile)
            return null;

        Transform grid = spawnTile.transform.parent;
        if (grid == null || goalTile.transform.parent != grid)
            return null;

        var tiles = new Dictionary<Vector2Int, HexTile>();
        foreach (Transform child in grid)
        {
            if (child.TryGetComponent(out HexTile tile) && tile.enabled && child.gameObject.activeInHierarchy &&
                tile.SupportsWalking && Mathf.Approximately(tile.WalkSurfaceHeight, WalkableHeight))
                tiles.TryAdd(tile.GridPosition, tile);
        }

        Vector2Int start = spawnTile.GridPosition;
        Vector2Int goal = goalTile.GridPosition;
        if (!tiles.TryGetValue(start, out HexTile startTile) || startTile != spawnTile ||
            !tiles.TryGetValue(goal, out HexTile endTile) || endTile != goalTile)
            return null;

        // Breadth-first search gives the route with the fewest steps between hexes.
        var parents = new Dictionary<Vector2Int, Vector2Int> { { start, start } };
        var open = new Queue<Vector2Int>();
        open.Enqueue(start);

        while (open.Count > 0)
        {
            Vector2Int cell = open.Dequeue();
            if (cell == goal)
            {
                var path = new List<HexTile> { goalTile };
                while (cell != start)
                {
                    cell = parents[cell];
                    path.Add(tiles[cell]);
                }

                path.Reverse();
                return path;
            }

            Vector2Int[] neighbours = (cell.x & 1) == 0 ? EvenColumnNeighbours : OddColumnNeighbours;
            foreach (Vector2Int offset in neighbours)
            {
                Vector2Int next = cell + offset;
                if (tiles.ContainsKey(next) && parents.TryAdd(next, cell))
                    open.Enqueue(next);
            }
        }

        return null;
    }

    /// <summary>Returns a rounded world-space path, or null if the lane is blocked.</summary>
    public List<Vector3> GetWaypoints()
    {
        activePath = FindPath();
        return activePath == null ? null : BuildWaypoints(activePath);
    }

    private static List<Vector3> BuildWaypoints(List<HexTile> path)
    {
        var waypoints = new List<Vector3> { SurfaceCenter(path[0]) };
        for (int i = 1; i < path.Count - 1; i++)
        {
            Vector3 corner = SurfaceCenter(path[i]);
            Vector3 incoming = corner - SurfaceCenter(path[i - 1]);
            Vector3 outgoing = SurfaceCenter(path[i + 1]) - corner;
            float trim = Mathf.Min(CornerTrim, Mathf.Min(incoming.magnitude, outgoing.magnitude) * 0.35f);
            if (trim <= 0.001f || Vector3.Dot(incoming.normalized, outgoing.normalized) > 0.999f)
            {
                waypoints.Add(corner);
                continue;
            }

            // Round the turn inside the tile, tangent to both straight route segments.
            Vector3 entry = corner - incoming.normalized * trim;
            Vector3 exit = corner + outgoing.normalized * trim;
            waypoints.Add(entry);
            for (int segment = 1; segment <= CornerSegments; segment++)
            {
                float t = (float)segment / CornerSegments;
                Vector3 a = Vector3.Lerp(entry, corner, t);
                Vector3 b = Vector3.Lerp(corner, exit, t);
                waypoints.Add(Vector3.Lerp(a, b, t));
            }
        }

        waypoints.Add(SurfaceCenter(path[path.Count - 1]));
        return waypoints;
    }

    private Transform CreateCube(string label, Vector3 position, Vector3 size, Color color)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = label;
        cube.transform.SetParent(previewRoot, false);
        cube.transform.position = position;
        cube.transform.localScale = size;
        Destroy(cube.GetComponent<Collider>());

        var renderer = cube.GetComponent<Renderer>();
        renderer.sharedMaterial = previewMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetColor(BaseColor, color);
        renderer.SetPropertyBlock(properties);
        return cube.transform;
    }

    private static Vector3 MarkerPosition(HexTile tile)
    {
        return SurfaceCenter(tile) + Vector3.up * (MarkerSize.y * 0.5f + 0.01f);
    }

    private static Vector3 SurfaceCenter(HexTile tile)
    {
        return tile.transform.TransformPoint(Vector3.up * tile.WalkSurfaceHeight);
    }
}
