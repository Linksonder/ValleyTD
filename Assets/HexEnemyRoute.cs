using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class HexEnemyRoute : MonoBehaviour
{
    private const float WalkableHeight = 1f;
    private const float CornerTrim = 0.42f;
    private const int CornerSegments = 10;
    private const float TurnSpeed = 360f;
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
    [SerializeField, Min(0.1f)] private float spawnInterval = 1.5f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 0.9f;
    [SerializeField, Min(0.1f)] private float animationSpeed = 1.3f / 1.5f;
    [SerializeField, Min(0.1f)] private float monsterHeight = 0.85f;

    private Transform previewRoot;
    private Material previewMaterial;
    private Material contactShadowMaterial;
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
        // The tiles generate their meshes and snap to the grid on enable.
        yield return null;
        List<HexTile> path = FindPath();
        activePath = path;
        if (path == null)
        {
            Debug.LogWarning($"No enemy route. Pick two different tiles in the same grid connected by tiles with Height = {WalkableHeight}.", this);
            yield break;
        }

        previewMaterial = Resources.Load<Material>("HexTile/HexRock");
        contactShadowMaterial = Resources.Load<Material>("UnitContactShadow");
        previewRoot = new GameObject("Route Preview").transform;
        previewRoot.SetParent(transform, false);
        CreateCube("Spawn", MarkerPosition(spawnTile), MarkerSize, SpawnColor);
        CreateCube("Goal", MarkerPosition(goalTile), MarkerSize, GoalColor);
        yield return SpawnEnemies(path);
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
        if (Application.IsPlaying(gameObject))
            return;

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

    private IEnumerator SpawnEnemies(List<HexTile> path)
    {
        var pool = Resources.Load<HexMonsterPool>("HexMonsters");
        GameObject[] choices = pool != null ? pool.GetSpawnChoices() : System.Array.Empty<GameObject>();
        if (choices.Length == 0)
        {
            Debug.LogWarning("The HexMonsters pool does not contain any monster prefabs.", this);
            yield break;
        }

        var delay = new WaitForSeconds(Mathf.Max(0.1f, spawnInterval));
        List<Vector3> waypoints = BuildWaypoints(path);

        while (true)
        {
            GameObject prefab = choices[Random.Range(0, choices.Length)];
            GameObject monster = Instantiate(prefab, waypoints[0], Quaternion.identity, previewRoot);
            monster.name = prefab.name;
            if (!monster.TryGetComponent<EnemyHealth>(out _))
                monster.AddComponent<EnemyHealth>();
            float groundOffset = PrepareMonster(monster, pool.PaletteMaterial);
            Animator animator = monster.GetComponentInChildren<Animator>();
            bool hasAnimation = animator != null && animator.runtimeAnimatorController != null;
            if (hasAnimation)
                animator.speed = Mathf.Max(0.1f, animationSpeed);
            StartCoroutine(MoveEnemy(monster.transform, waypoints, groundOffset, useBob: !hasAnimation));
            yield return delay;
        }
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

    public float PrepareMonster(GameObject monster, Material paletteMaterial)
    {
        Renderer[] renderers = monster.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return 0f;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            if (paletteMaterial == null)
                continue;

            Material[] materials = renderer.sharedMaterials;
            System.Array.Fill(materials, paletteMaterial);
            renderer.sharedMaterials = materials;
        }

        if (bounds.size.y <= Mathf.Epsilon)
            return 0f;

        float scale = Mathf.Max(0.1f, monsterHeight) / bounds.size.y;
        monster.transform.localScale *= scale;
        return (monster.transform.position.y - bounds.min.y) * scale;
    }

    private IEnumerator MoveEnemy(Transform enemy, List<Vector3> waypoints, float groundOffset, bool useBob)
    {
        Transform contactShadow = CreateContactShadow(enemy);
        float speed = Mathf.Max(0.1f, moveSpeed);
        Vector3 position = waypoints[0];
        float distanceWalked = 0f;
        int waypoint = 1;
        Vector3 heading = waypoints[1] - position;
        heading.y = 0f;
        if (heading.sqrMagnitude > 0.000001f)
            enemy.rotation = Quaternion.LookRotation(heading);

        while (enemy != null && enemy.gameObject.activeInHierarchy && waypoint < waypoints.Count)
        {
            float remaining = speed * Time.deltaTime;
            // Carry unused travel distance across short curve segments to keep speed steady.
            while (remaining > 0f && waypoint < waypoints.Count)
            {
                Vector3 destination = waypoints[waypoint];
                float length = Vector3.Distance(position, destination);
                float travel = Mathf.Min(length, remaining);
                position = Vector3.MoveTowards(position, destination, travel);
                distanceWalked += travel;
                remaining -= travel;
                if (travel >= length)
                    waypoint++;
            }

            if (waypoint < waypoints.Count)
            {
                heading = waypoints[waypoint] - waypoints[waypoint - 1];
                heading.y = 0f;
                if (heading.sqrMagnitude > 0.000001f)
                    enemy.rotation = Quaternion.RotateTowards(enemy.rotation,
                        Quaternion.LookRotation(heading), TurnSpeed * Time.deltaTime);
            }

            float bob = useBob ? Mathf.Abs(Mathf.Sin(distanceWalked * 9f)) * 0.04f : 0f;
            enemy.position = position + Vector3.up * (groundOffset + bob);
            if (contactShadow != null)
                contactShadow.position = position + Vector3.up * .008f;
            if (waypoint < waypoints.Count)
                yield return null;
        }

        if (enemy != null)
        {
            if (enemy.TryGetComponent(out EnemyHealth health)) health.ReachGoal();
            else Destroy(enemy.gameObject);
        }
    }

    private Transform CreateContactShadow(Transform enemy)
    {
        if (contactShadowMaterial == null)
            return null;

        var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        shadow.name = "Contact Shadow";
        Collider collider = shadow.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        Transform shadowTransform = shadow.transform;
        shadowTransform.SetParent(enemy, false);
        shadowTransform.rotation = Quaternion.Euler(90f, 0f, 0f);
        float diameter = Mathf.Max(.12f, monsterHeight * .65f);
        Vector3 scale = enemy.lossyScale;
        shadowTransform.localScale = new Vector3(diameter / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
            diameter / Mathf.Max(.0001f, Mathf.Abs(scale.z)), 1f);
        var renderer = shadow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = contactShadowMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return shadowTransform;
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

