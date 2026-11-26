using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HexDecorations : MonoBehaviour
{
    [SerializeField, Min(0)] private int seed = 1;
    [SerializeField] private GameObject[] trees = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] rocks = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] flowers = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] grass = Array.Empty<GameObject>();
    [SerializeField, HideInInspector] private Transform generatedRoot;
    [SerializeField, HideInInspector] private List<GameObject> treeInstances = new List<GameObject>();
    [SerializeField, HideInInspector] private List<GameObject> towerHiddenTrees = new List<GameObject>();
    private bool? appliedTowerOccupancy;
    private bool towerOccupied;
    private bool pathOccupied;

    public void ApplyPathOccupancy(bool occupied)
    {
        if (pathOccupied == occupied) return;
        pathOccupied = occupied;
        ApplyTowerOccupancy(towerOccupied);
    }

    [SerializeField, Range(0,1)] private float emptyHexChance = .45f;
    [SerializeField, Range(0,1), Tooltip("Chance of a second decoration on a non-empty hex.")]
    private float secondDecorationChance = .25f;
    [SerializeField, Range(0,1), Tooltip("Chance of one tree on a non-empty hex, within the two-decoration limit.")]
    private float treeChance = .08f;
    private readonly List<GameObject> runtimeHiddenDecorations = new List<GameObject>();

    private void OnTransformChildrenChanged()
    {
        appliedTowerOccupancy = null;
    }

    internal void ApplyTowerOccupancy(bool occupied, bool recordUndo = false)
    {
        towerOccupied = occupied;
        occupied |= pathOccupied;
        if (appliedTowerOccupancy == occupied)
            return;
#if UNITY_EDITOR
        if (recordUndo)
            Undo.RecordObject(this, "Update Tower Trees");
        // Runtime prefab clones do not reliably retain editor prefab-source links.
        // Keep the serialized tree references while playing.
        if (!Application.isPlaying)
        {
            treeInstances.Clear();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                if (source != null && Array.IndexOf(trees, source) >= 0)
                    treeInstances.Add(child.gameObject);
            }
        }
#endif
        if (occupied)
        {
            towerHiddenTrees.RemoveAll(tree => tree == null);
            foreach (GameObject tree in treeInstances)
            {
                if (tree == null || !tree.activeSelf)
                    continue;
#if UNITY_EDITOR
                if (recordUndo)
                    Undo.RecordObject(tree, "Update Tower Trees");
#endif
                towerHiddenTrees.Add(tree);
                tree.SetActive(false);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
#endif
            }
        }
        else
        {
            foreach (GameObject tree in towerHiddenTrees)
            {
                if (tree == null)
                    continue;
#if UNITY_EDITOR
                if (recordUndo)
                    Undo.RecordObject(tree, "Update Tower Trees");
#endif
                tree.SetActive(true);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
#endif
            }
            towerHiddenTrees.Clear();
        }
        if (Application.isPlaying)
        {
            if (occupied)
            {
                // Clear the whole decoration footprint, including rocks and undergrowth.
                foreach (Transform child in transform)
                    if (child.gameObject.activeSelf)
                    {
                        runtimeHiddenDecorations.Add(child.gameObject);
                        child.gameObject.SetActive(false);
                    }
            }
            else
            {
                foreach (var decoration in runtimeHiddenDecorations)
                    if (decoration != null) decoration.SetActive(true);
                runtimeHiddenDecorations.Clear();
            }
        }
        appliedTowerOccupancy = occupied;
#if UNITY_EDITOR
        if (!Application.isPlaying)
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
    }

#if UNITY_EDITOR
    private const int MaxPlacementAttempts = 48;
    private const int MaxRocks = 1;
    private const float DecorationSizeMultiplier = 1.15f;
    private const float PlacementGap = 0.04f;
    private const float TreeEdgeMargin = 0.15f;
    private const float GroundEdgeMargin = 0.04f;
    private const string UndoAction = "Generate Hex Decorations";

    private readonly struct Footprint
    {
        public readonly Vector2 Center;
        public readonly float Radius;

        public Footprint(Vector2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    public void RepopulateSparse()
    {
        var remove=new List<GameObject>();
        foreach(Transform child in transform)
        {
            var source=PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
            if(child==generatedRoot||source!=null&&(Array.IndexOf(trees,source)>=0||Array.IndexOf(rocks,source)>=0||Array.IndexOf(flowers,source)>=0||Array.IndexOf(grass,source)>=0))remove.Add(child.gameObject);
        }
        foreach(var item in remove)Undo.DestroyObjectImmediate(item);
        generatedRoot=null;treeInstances.Clear();towerHiddenTrees.Clear();appliedTowerOccupancy=null;Generate(false);
    }
    public void Generate(bool randomize)
    {
        HexTile tile = GetComponentInParent<HexTile>(true);
        if (tile == null)
        {
            Debug.LogWarning("Place Hex Decorations under a Hex Tile.", this);
            return;
        }

        GameObject[] treeChoices = Array.FindAll(trees, IsPrefab);
        GameObject[] rockChoices = Array.FindAll(rocks, IsPrefab);
        GameObject[] flowerChoices = Array.FindAll(flowers, IsPrefab);
        GameObject[] grassChoices = Array.FindAll(grass, IsPrefab);
        if (treeChoices.Length + rockChoices.Length + flowerChoices.Length + grassChoices.Length == 0)
        {
            Debug.LogWarning("Assign at least one decoration prefab before generating.", this);
            return;
        }

        int nextSeed = seed;
        if (randomize)
        {
            do
                nextSeed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            while (nextSeed == seed);
        }

        var random = new System.Random(nextSeed);
        int budget = random.NextDouble() < emptyHexChance ? 0 : (random.NextDouble() < secondDecorationChance ? 2 : 1);
        int rockCount = 0, flowerCount = 0, grassCount = 0;
        Transform tileTransform = tile.transform;
        var occupied = new List<Footprint>();
        Footprint towerFootprint = default;
        bool reserveTower = tile.TowerSlot != null && tile.TowerSlot.Tower != null &&
            TryGetFootprint(tile.TowerSlot.Tower.transform, tileTransform, out towerFootprint);
        bool hasTree = false;
        int existingRocks = 0;
        foreach (Transform child in transform)
        {
            if (child == generatedRoot)
                continue;

            if (child.gameObject.activeSelf && TryGetFootprint(child, tileTransform, out Footprint footprint))
                occupied.Add(footprint);

            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
            hasTree |= Array.IndexOf(treeChoices, source) >= 0;
            if (Array.IndexOf(rockChoices, source) >= 0)
                existingRocks++;
        }
        // Existing manually placed decorations also consume the shared two-item limit.
        budget = Mathf.Max(0, budget - occupied.Count);
        bool addTree = budget > 0 && !hasTree && treeChoices.Length > 0 && random.NextDouble() < treeChance;
        if (addTree) budget--;
        for (int i = 0; i < budget; i++)
        {
            int rockWeight = rockChoices.Length > 0 && existingRocks + rockCount < MaxRocks ? 3 : 0;
            int flowerWeight = flowerChoices.Length > 0 ? 2 : 0;
            int grassWeight = grassChoices.Length > 0 ? 5 : 0;
            int total = rockWeight + flowerWeight + grassWeight;
            if (total == 0) break;
            int pick = random.Next(total);
            if (pick < rockWeight) rockCount++;
            else if (pick < rockWeight + flowerWeight) flowerCount++;
            else grassCount++;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoAction);

        try
        {
            var generated = new GameObject("Generated Decorations");
            generated.transform.SetParent(transform, false);
            Undo.RegisterCreatedObjectUndo(generated, UndoAction);

            Transform parent = generated.transform;
            int footprintsBeforeTree = occupied.Count;
            if (addTree)
            {
                bool largeTree = random.Next(2) == 0;
                float treeRadius = largeTree ? Sample(random, 0.29f, 0.46f) : Sample(random, 0.16f, 0.25f);
                if (!Spawn(treeChoices, parent, tileTransform, occupied, random, treeRadius, TreeEdgeMargin))
                    Spawn(treeChoices, parent, tileTransform, occupied, random, 0.16f, TreeEdgeMargin);
            }

            if (reserveTower)
            {
                // Keep the hidden tree available for removal of the tower, without reserving its space.
                occupied.RemoveRange(footprintsBeforeTree, occupied.Count - footprintsBeforeTree);
                occupied.Add(towerFootprint);
            }

            for (int i = 0; i < rockCount; i++)
            {
                float rockRadius = i == 0 ? Sample(random, 0.13f, 0.21f) : Sample(random, 0.08f, 0.14f);
                Spawn(rockChoices, parent, tileTransform, occupied, random, rockRadius, GroundEdgeMargin);
            }
            for (int i = 0; i < flowerCount; i++)
                Spawn(flowerChoices, parent, tileTransform, occupied, random, Sample(random, 0.06f, 0.12f), GroundEdgeMargin);
            for (int i = 0; i < grassCount; i++)
                Spawn(grassChoices, parent, tileTransform, occupied, random, Sample(random, 0.05f, 0.09f), GroundEdgeMargin);

            Transform previousRoot = generatedRoot;
            Undo.RecordObject(this, UndoAction);
            seed = nextSeed;
            generatedRoot = generated.transform;
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            Undo.FlushUndoRecordObjects();

            if (previousRoot != null && previousRoot.parent == transform)
                Undo.DestroyObjectImmediate(previousRoot.gameObject);

            appliedTowerOccupancy = null;
            ApplyTowerOccupancy(tile.TowerSlot != null && tile.TowerSlot.Tower != null, recordUndo: true);
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }

    private static bool IsPrefab(GameObject candidate)
    {
        return candidate != null && PrefabUtility.IsPartOfPrefabAsset(candidate);
    }

    private static bool Spawn(
        GameObject[] choices, Transform parent, Transform tile, List<Footprint> occupied,
        System.Random random, float targetRadius, float edgeMargin)
    {
        if (choices.Length == 0)
            return false;

        targetRadius *= DecorationSizeMultiplier;
        float inradius = Mathf.Sqrt(3f) * 0.5f * HexTile.Radius;
        float availableRadius = HexTile.Radius * (1f - (targetRadius + edgeMargin) / inradius);
        if (availableRadius <= 0f)
            return false;

        GameObject prefab = choices[random.Next(choices.Length)];
        var rotation = Quaternion.Euler(0f, Sample(random, 0f, 360f), 0f);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(instance, UndoAction);
        Undo.RecordObject(instance.transform, UndoAction);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, rotation);
        instance.transform.localScale = prefab.transform.localScale;

        if (TryGetFootprint(instance.transform, tile, out Footprint bounds) && bounds.Radius > 0f)
        {
            // Normalize by model width so narrow and wide prefabs fit the same layout rules.
            float scale = targetRadius / bounds.Radius;
            instance.transform.localScale *= scale;
            Vector3 initialPivot = tile.InverseTransformPoint(instance.transform.position);
            Vector2 pivotOffset = (new Vector2(initialPivot.x, initialPivot.z) - bounds.Center) * scale;
            for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
            {
                float angle = Sample(random, 0f, 2f * Mathf.PI);
                float distance = availableRadius * Mathf.Sqrt((float)random.NextDouble());
                var center = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                var candidate = new Footprint(center, targetRadius);
                if (!Fits(candidate, edgeMargin, occupied))
                    continue;

                Vector2 pivot = center + pivotOffset;
                instance.transform.position = tile.TransformPoint(new Vector3(pivot.x, initialPivot.y, pivot.y));
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                occupied.Add(candidate);
                return true;
            }
        }

        Undo.DestroyObjectImmediate(instance);
        return false;
    }

    private static bool Fits(Footprint candidate, float edgeMargin, List<Footprint> occupied)
    {
        float inradius = Mathf.Sqrt(3f) * 0.5f * HexTile.Radius;
        for (int side = 0; side < 6; side++)
        {
            float angle = (30f + 60f * side) * Mathf.Deg2Rad;
            var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (Vector2.Dot(candidate.Center, normal) + candidate.Radius + edgeMargin > inradius)
                return false;
        }

        foreach (Footprint other in occupied)
        {
            float clearance = candidate.Radius + other.Radius + PlacementGap;
            if ((candidate.Center - other.Center).sqrMagnitude < clearance * clearance)
                return false;
        }

        return true;
    }

    private static bool TryGetFootprint(Transform root, Transform tile, out Footprint footprint)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        footprint = default;
        if (renderers.Length == 0)
            return false;

        // Project each renderer's bounds into tile space and enclose them in a circle.
        var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (Renderer renderer in renderers)
        {
            Bounds local = renderer.localBounds;
            Matrix4x4 toTile = tile.worldToLocalMatrix * renderer.localToWorldMatrix;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = toTile.MultiplyPoint3x4(new Vector3(
                    (corner & 1) == 0 ? local.min.x : local.max.x,
                    (corner & 2) == 0 ? local.min.y : local.max.y,
                    (corner & 4) == 0 ? local.min.z : local.max.z));
                var projected = new Vector2(point.x, point.z);
                min = Vector2.Min(min, projected);
                max = Vector2.Max(max, projected);
            }
        }

        footprint = new Footprint((min + max) * 0.5f, (max - min).magnitude * 0.5f);
        return true;
    }

    private static float Sample(System.Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }
#endif
}
