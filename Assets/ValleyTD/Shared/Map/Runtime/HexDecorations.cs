using UnityEngine;
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class HexDecorations : MonoBehaviour
{
    // Keep the original serialized field name so existing generated roots survive migration.
    [SerializeField, HideInInspector] private Transform generatedRoot;
    private bool towerOccupied;
    private bool pathOccupied;

    public void ApplyPathOccupancy(bool occupied)
    {
        pathOccupied = occupied;
        ApplyVisibility(false);
    }

    internal void ApplyTowerOccupancy(bool occupied, bool recordUndo = false)
    {
        towerOccupied = occupied;
        ApplyVisibility(recordUndo);
    }

    private void ApplyVisibility(bool recordUndo)
    {
        bool visible = !towerOccupied && !pathOccupied;
        if (generatedRoot == null || generatedRoot.gameObject.activeSelf == visible) return;
#if UNITY_EDITOR
        if (recordUndo && !Application.isPlaying)
            Undo.RecordObject(generatedRoot.gameObject, "Update Hex Decorations");
#endif
        generatedRoot.gameObject.SetActive(visible);
#if UNITY_EDITOR
        if (!Application.isPlaying)
            PrefabUtility.RecordPrefabInstancePropertyModifications(generatedRoot.gameObject);
#endif
    }

#if UNITY_EDITOR
    private const string UndoAction = "Generate Hex Decorations";
    private const int PlacementAttempts = 32;

    // Category order: trees, rocks, flowers, grass.
    // Small approximate footprints (relative to hex radius), not renderer bounds.
    private static readonly float[] Footprints = { .085f, .11f, .045f, .025f };
    private static readonly float[] EdgeMargins = { .22f, .13f, .065f, .045f };

    public void Generate(HexMapDecorations map, int tileSeed)
    {
        var tile = GetComponentInParent<HexTile>(true);
        if (tile == null || map == null) return;
        if (tile.IsRiver) { ClearGenerated(); return; }

        var random = new System.Random(tileSeed);
        GameObject[][] choices = {
            ValidPrefabs(map.trees), ValidPrefabs(map.rocks),
            ValidPrefabs(map.flowers), ValidPrefabs(map.grass)
        };
        int[] weights = { map.treeWeight, map.rockWeight, map.flowerWeight, map.grassWeight };
        for (int i = 0; i < weights.Length; i++)
            weights[i] = choices[i].Length == 0 ? 0 : Mathf.Max(0, weights[i]);

        int min = Mathf.Clamp(map.decorationsPerCluster.x, 0, 12);
        int max = Mathf.Clamp(map.decorationsPerCluster.y, min, 12);
        // Squaring the roll favors empty/sparse hexes, with occasional dense clusters.
        int count = min + (int)(Math.Pow(random.NextDouble(), 2) * (max - min + 1));
        int dominant = PickType(random, weights);
        if (count == 0 || dominant < 0) { ClearGenerated(); return; }

        var types = new int[count];
        for (int i = 0; i < count; i++)
            types[i] = i == 0 || random.NextDouble() < map.compositionStrength
                ? dominant : PickType(random, weights);
        Array.Sort(types); // Place trees and rocks before the smaller decorations.

        var generated = new GameObject("Generated Decorations");
        generated.transform.SetParent(transform, false);
        Undo.RegisterCreatedObjectUndo(generated, UndoAction);
        Transform parent = generated.transform;
        float radius = HexTile.Radius;
        Vector2 center = RandomDisk(random, radius * .42f);
        float spread = radius * Mathf.Lerp(.24f, .75f, map.clusterSpread);
        var placed = new List<(Vector2 position, float radius)>();
        float minScale = Mathf.Clamp(map.decorationScale.x, .25f, 2f);
        float maxScale = Mathf.Clamp(map.decorationScale.y, minScale, 2f);
        float surfaceY = tile.transform.InverseTransformPoint(parent.position).y;

        foreach (int type in types)
        {
            float scale = Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
            float footprint = Footprints[type] * radius * scale;
            // Inscribed circle keeps pivots away from all six edges, with a category margin.
            float limit = radius * Mathf.Max(0f, .866f - EdgeMargins[type] * scale - .025f);
            for (int attempt = 0; attempt < PlacementAttempts; attempt++)
            {
                Vector2 position = placed.Count == 0 && attempt == 0
                    ? center : center + RandomDisk(random, spread);
                if (position.sqrMagnitude > limit * limit) continue;
                if (placed.Exists(p => (p.position - position).sqrMagnitude <
                    Mathf.Pow(p.radius + footprint, 2))) continue;

                GameObject prefab = choices[type][random.Next(choices[type].Length)];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                Undo.RegisterCreatedObjectUndo(instance, UndoAction);
                Undo.RecordObject(instance.transform, UndoAction);
                instance.transform.position = tile.transform.TransformPoint(
                    new Vector3(position.x, surfaceY, position.y));
                instance.transform.localRotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
                instance.transform.localScale = prefab.transform.localScale * scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                placed.Add((position, footprint));
                break;
            }
        }

        ReplaceRoot(parent);
        ApplyTowerOccupancy(tile.TowerSlot != null && tile.TowerSlot.Tower != null, true);
    }

    public void ClearGenerated() => ReplaceRoot(null);

    private void ReplaceRoot(Transform replacement)
    {
        Transform previous = generatedRoot;
        if (previous == replacement) return;
        Undo.RecordObject(this, UndoAction);
        generatedRoot = replacement;
        PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        Undo.FlushUndoRecordObjects();
        if (previous != null && previous.parent == transform)
            Undo.DestroyObjectImmediate(previous.gameObject);
    }

    private static GameObject[] ValidPrefabs(GameObject[] prefabs)
        => Array.FindAll(prefabs ?? Array.Empty<GameObject>(),
            p => p != null && PrefabUtility.IsPartOfPrefabAsset(p));

    private static int PickType(System.Random random, int[] weights)
    {
        int total = 0;
        foreach (int weight in weights) total += weight;
        if (total == 0) return -1;
        int pick = random.Next(total);
        for (int i = 0; i < weights.Length; i++)
        {
            pick -= weights[i];
            if (pick < 0) return i;
        }
        return -1;
    }

    private static Vector2 RandomDisk(System.Random random, float radius)
    {
        float angle = (float)random.NextDouble() * 2f * Mathf.PI;
        float distance = radius * Mathf.Sqrt((float)random.NextDouble());
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    // Compatibility for an existing per-hex custom editor, if the project has one.
    // The map remains the only settings source; a local randomization is not a map seed change.
    public void Generate(bool randomize)
    {
        var map = GetComponentInParent<HexMapDecorations>(true);
        var tile = GetComponentInParent<HexTile>(true);
        if (map == null || tile == null) return;
        var cell = new SerializedObject(tile).FindProperty("gridPosition").vector2IntValue;
        Generate(map, randomize ? Guid.NewGuid().GetHashCode() & int.MaxValue : map.GetTileSeed(cell));
    }

    public void RepopulateSparse() => Generate(false);
#endif
}
