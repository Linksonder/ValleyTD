using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class HexTile : MonoBehaviour
{
    internal const int SideCount = 6;
    private const int SegmentsPerSide = 5;
    internal const float Radius = 1f;
    private const float MinimumHeight = 0.05f;
    private const float MinimumEdgeDepth = 0.005f;
    private const float MaximumEdgeDepth = 0.15f;

    [SerializeField, Tooltip("X is the column, Y is the row. Odd columns are offset by half a row.")]
    private Vector2Int gridPosition;
    [SerializeField, Min(MinimumHeight)] private float height = 0.5f;
    [SerializeField, FormerlySerializedAs("edgeSize"), Range(MinimumEdgeDepth, MaximumEdgeDepth)]
    private float grassEdgeDepth = 0.025f;
    [SerializeField, Tooltip("Direct child that follows the tile surface. Parent decoration prefabs to it.")]
    private Transform decorationRoot;
    [SerializeField, HideInInspector] private HexTowerSlot towerSlot;

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh generatedMesh;
    private Vector2Int generatedGridPosition;
    private float generatedHeight;
    private float generatedEdgeDepth;

    internal Vector2Int GridPosition => gridPosition;
    internal float SurfaceHeight => Mathf.Max(MinimumHeight, height);
    public HexTowerSlot TowerSlot => towerSlot;
    public bool IsRiver => GetComponent<RiverHex>() != null;
    internal void ApplyViewHeight(float value)
    {
        height = Mathf.Max(MinimumHeight, value);
        if (generatedMesh != null) Rebuild(height, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        ApplySurfaceHeight(height);
    }
    internal float WalkSurfaceHeight => TryGetComponent(out RiverHex river) && river.isCrossing ? river.crossingHeight : SurfaceHeight;
    internal bool SupportsWalking => !TryGetComponent(out RiverHex river) || river.isCrossing;

    public bool CanRaise
    {
        get
        {
            if (!isActiveAndEnabled || IsRiver) return false;
            foreach (HexEnemyRoute route in FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None))
                if (route.IsRouteTile(this)) return false;
            return true;
        }
    }

    public bool TryRaise()
    {
        if (!Application.isPlaying || !CanRaise) return false;
        height = SurfaceHeight + 1f;
        if (generatedMesh != null)
            Rebuild(height, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        EnsureTowerSlot();
        ApplySurfaceHeight(height);
        return true;
    }

    internal void SetGridPosition(Vector2Int position)
    {
        gridPosition = position;
        ApplyGridPosition();
    }

    private void OnEnable()
    {
        meshFilter = GetComponent<MeshFilter>();
        EnsureTowerSlot();
        originalMesh = meshFilter.sharedMesh;
        generatedMesh = new Mesh { name = "Hex Tile", hideFlags = HideFlags.DontSave };

        Rebuild(SurfaceHeight, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        meshFilter.sharedMesh = generatedMesh;
        ApplyDefaultMaterials();
        ApplyGridPosition();
        ApplySurfaceHeight(generatedHeight);
    }

    private void ApplyDefaultMaterials()
    {
        var meshRenderer = GetComponent<MeshRenderer>();
        Material[] materials = meshRenderer.sharedMaterials;
        if (materials.Length == 2 && materials[0] != null && materials[1] != null)
            return;

        Material grass = materials.Length > 0 ? materials[0] : null;
        Material rock = materials.Length > 1 ? materials[1] : null;

        // Migrate the single gray material used by the first version of the tile.
        if (materials.Length == 1 && grass == GraphicsSettings.currentRenderPipeline?.defaultMaterial)
            grass = null;

        if (grass == null)
            grass = Resources.Load<Material>("HexTile/HexGrass");
        if (rock == null)
            rock = Resources.Load<Material>("HexTile/HexRock");

        meshRenderer.sharedMaterials = new[] { grass, rock };
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (Application.isPlaying) return;
        ApplyGridPosition();
        float tileHeight = SurfaceHeight;
        float edgeDepth = Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth);
        if (generatedMesh != null &&
            (gridPosition != generatedGridPosition || tileHeight != generatedHeight || edgeDepth != generatedEdgeDepth))
            Rebuild(tileHeight, edgeDepth);
        EnsureTowerSlot();
        ApplySurfaceHeight(tileHeight);
    }
#endif

    internal void RefreshOccupancy() => ApplySurfaceHeight(SurfaceHeight);

    private void EnsureTowerSlot()
    {
        if (towerSlot != null && towerSlot.transform.parent == transform)
            return;

        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out HexTowerSlot existing))
            {
                towerSlot = existing;
                return;
            }
        }

        var slot = new GameObject("Tower Slot");
        slot.transform.SetParent(transform, false);
        towerSlot = slot.AddComponent<HexTowerSlot>();
    }

    private void ApplySurfaceHeight(float tileHeight)
    {
        if (decorationRoot != null && decorationRoot.parent == transform)
        {
            Vector3 position = decorationRoot.localPosition;
            if (position.y != tileHeight)
                decorationRoot.localPosition = new Vector3(position.x, tileHeight, position.z);
            if (decorationRoot.TryGetComponent(out HexDecorations decorations))
                decorations.ApplyTowerOccupancy(towerSlot != null && towerSlot.Tower != null);
        }
        if (towerSlot != null)
            towerSlot.transform.localPosition = Vector3.up * tileHeight;
    }

    private Vector2 GetGridOffset()
    {
        float x = gridPosition.x * (1.5f * Radius);
        // The low bit also identifies odd columns at negative coordinates.
        float rowOffset = (gridPosition.x & 1) * 0.5f;
        float z = (gridPosition.y + rowOffset) * (Mathf.Sqrt(3f) * Radius);
        return new Vector2(x, z);
    }

    private void ApplyGridPosition()
    {
        Vector2 offset = GetGridOffset();
        Vector3 position = transform.localPosition;
        if (position.x != offset.x || position.z != offset.y)
            transform.localPosition = new Vector3(offset.x, position.y, offset.y);
    }

    private void OnDisable()
    {
        if (generatedMesh == null)
            return;

        if (meshFilter != null && meshFilter.sharedMesh == generatedMesh)
            meshFilter.sharedMesh = originalMesh;

        if (Application.IsPlaying(gameObject))
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);

        generatedMesh = null;
    }

    private void Rebuild(float tileHeight, float edgeDepth)
    {
        const int perimeterCount = SideCount * SegmentsPerSide;
        const int capSize = 1 + perimeterCount;
        const int wallSize = 3 * (SegmentsPerSide + 1);
        var vertices = new Vector3[2 * capSize + SideCount * wallSize];
        var grassTriangles = new int[perimeterCount * 9];
        var rockTriangles = new int[perimeterCount * 9];
        Vector3 topOffset = Vector3.up * tileHeight;
        float baseDepth = Mathf.Min(edgeDepth, tileHeight * 0.3f);
        vertices[capSize] = topOffset;

        for (int side = 0; side < SideCount; side++)
        {
            Vector3 start = CornerPosition(side);
            Vector3 end = CornerPosition((side + 1) % SideCount);
            for (int segment = 0; segment < SegmentsPerSide; segment++)
            {
                int rim = 1 + side * SegmentsPerSide + segment;
                vertices[rim] = Vector3.Lerp(start, end, (float)segment / SegmentsPerSide);
                vertices[capSize + rim] = vertices[rim] + topOffset;
            }
        }

        int grassIndex = 0;
        int rockIndex = 0;
        for (int sample = 0; sample < perimeterCount; sample++)
        {
            int rim = 1 + sample;
            int nextRim = 1 + (sample + 1) % perimeterCount;
            rockTriangles[rockIndex++] = 0;
            rockTriangles[rockIndex++] = rim;
            rockTriangles[rockIndex++] = nextRim;

            grassTriangles[grassIndex++] = capSize;
            grassTriangles[grassIndex++] = capSize + nextRim;
            grassTriangles[grassIndex++] = capSize + rim;
        }

        for (int side = 0; side < SideCount; side++)
        {
            int wall = 2 * capSize + side * wallSize;
            for (int segment = 0; segment <= SegmentsPerSide; segment++)
            {
                int sample = (side * SegmentsPerSide + segment) % perimeterCount;
                int column = wall + 3 * segment;
                float angle = sample * (2f * Mathf.PI / perimeterCount);
                float wave = 1f + 0.25f * Mathf.Sin(7f * angle) + 0.15f * Mathf.Sin(11f * angle + 0.7f);

                // All three vertices share the same X/Z. Only the material boundary varies in height.
                vertices[column] = vertices[1 + sample];
                vertices[column + 2] = vertices[capSize + 1 + sample];
                vertices[column + 1] = vertices[column + 2] - Vector3.up * (baseDepth * wave);
            }

            for (int segment = 0; segment < SegmentsPerSide; segment++)
            {
                int column = wall + 3 * segment;
                AppendQuad(rockTriangles, ref rockIndex, column, column + 3);
                AppendQuad(grassTriangles, ref grassIndex, column + 1, column + 4);
            }
        }

        // Project from above in grid space so neighbouring tiles share the same pattern.
        Vector2 gridOffset = GetGridOffset();
        var uvs = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
            uvs[i] = gridOffset + new Vector2(vertices[i].x, vertices[i].z);

        // Rock strata follow wall height rather than the top-down grass projection.
        for (int side = 0; side < SideCount; side++)
        {
            int wall = 2 * capSize + side * wallSize;
            for (int segment = 0; segment <= SegmentsPerSide; segment++)
            {
                int column = wall + 3 * segment;
                float alongWall = side + (float)segment / SegmentsPerSide;
                for (int level = 0; level < 3; level++)
                    uvs[column + level] = new Vector2(alongWall, vertices[column + level].y);
            }
        }

        generatedMesh.vertices = vertices;
        generatedMesh.uv = uvs;
        generatedMesh.subMeshCount = 2;
        generatedMesh.SetTriangles(grassTriangles, 0, false);
        generatedMesh.SetTriangles(rockTriangles, 1);
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateTangents();
        generatedGridPosition = gridPosition;
        generatedHeight = tileHeight;
        generatedEdgeDepth = edgeDepth;
    }

    internal static Vector3 CornerPosition(int corner)
    {
        float angle = corner * (2f * Mathf.PI / SideCount);
        return new Vector3(Mathf.Cos(angle) * Radius, 0f, Mathf.Sin(angle) * Radius);
    }

    private static void AppendQuad(int[] triangles, ref int index, int left, int right)
    {
        triangles[index++] = left;
        triangles[index++] = left + 1;
        triangles[index++] = right;

        triangles[index++] = right;
        triangles[index++] = left + 1;
        triangles[index++] = right + 1;
    }
}


