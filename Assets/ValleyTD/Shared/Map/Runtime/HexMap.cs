using UnityEngine;
using System;
using System.Collections.Generic;
using ValleyTD.Monsters;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class HexMap : MonoBehaviour
{
    private const int MaxDimension = 32;

    [Serializable]
    private sealed class TileMonsterAssignment
    {
        public Vector2Int position;
        public MonsterDefinitionAsset monster;
    }

    [SerializeField, Range(1, MaxDimension)] private int columns = 8;
    [SerializeField, Range(1, MaxDimension)] private int rows = 8;
    [SerializeField] private HexTile tilePrefab;
    [SerializeField] private int scenerySeed = 1347;
    [SerializeField, HideInInspector] private Transform generatedGrid;
    [SerializeField, HideInInspector] private List<TileMonsterAssignment> tileMonsters = new List<TileMonsterAssignment>();

    public int ScenerySeed => scenerySeed;

    public bool TryGetWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (generatedGrid == null) return false;
        bool found = false;
        foreach (Transform child in generatedGrid)
        {
            if (!child.gameObject.activeInHierarchy || !child.TryGetComponent(out HexTile tile) || !tile.enabled)
                continue;
            // Terrain only: decorations and towers must not change the pan limits.
            for (int side = 0; side < HexTile.SideCount; side++)
            {
                Vector3 corner = HexTile.CornerPosition(side);
                Vector3 bottom = child.TransformPoint(corner);
                Vector3 top = child.TransformPoint(corner + Vector3.up * tile.SurfaceHeight);
                if (!found) { bounds = new Bounds(bottom, Vector3.zero); found = true; }
                bounds.Encapsulate(bottom);
                bounds.Encapsulate(top);
            }
        }
        return found;
    }
#if UNITY_EDITOR
    public void BuildGrid()
    {
        if (tilePrefab == null || !PrefabUtility.IsPartOfPrefabAsset(tilePrefab))
        {
            Debug.LogWarning("Assign a Hex Tile prefab before building the grid.", this);
            return;
        }

        int width = Mathf.Clamp(columns, 1, MaxDimension);
        int depth = Mathf.Clamp(rows, 1, MaxDimension);
        const string action = "Build Hex Grid";
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(action);

        try
        {
            if (generatedGrid == null || generatedGrid.parent != transform)
            {
                var grid = new GameObject("Hex Grid");
                grid.transform.SetParent(transform, false);
                Undo.RegisterCreatedObjectUndo(grid, action);
                Undo.RecordObject(this, action);
                generatedGrid = grid.transform;
                PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            }

            var existing = new Dictionary<Vector2Int, HexTile>();
            for (int index = generatedGrid.childCount - 1; index >= 0; index--)
            {
                Transform child = generatedGrid.GetChild(index);
                if (!child.TryGetComponent(out HexTile tile))
                    continue;

                Vector2Int cell = tile.GridPosition;
                if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= depth ||
                    PrefabUtility.GetCorrespondingObjectFromSource(tile) != tilePrefab ||
                    !existing.TryAdd(cell, tile))
                    Undo.DestroyObjectImmediate(child.gameObject);
            }

            for (int column = 0; column < width; column++)
            {
                for (int row = 0; row < depth; row++)
                {
                    var cell = new Vector2Int(column, row);
                    if (existing.ContainsKey(cell))
                        continue;

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab.gameObject, generatedGrid);
                    instance.name = $"Hex ({column}, {row})";
                    Undo.RegisterCreatedObjectUndo(instance, action);
                    HexTile tile = instance.GetComponent<HexTile>();
                    Undo.RecordObjects(new UnityEngine.Object[] { tile, instance.transform }, action);
                    tile.SetGridPosition(cell);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                }
            }

            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (generatedGrid == null)
            return;

        Gizmos.color = new Color(0.85f, 0.94f, 0.67f, 0.65f);
        foreach (Transform child in generatedGrid)
        {
            if (!child.TryGetComponent(out HexTile tile))
                continue;

            Vector3 lift = Vector3.up * (tile.SurfaceHeight + 0.01f);
            for (int side = 0; side < HexTile.SideCount; side++)
            {
                Vector3 start = child.TransformPoint(HexTile.CornerPosition(side) + lift);
                Vector3 end = child.TransformPoint(HexTile.CornerPosition((side + 1) % HexTile.SideCount) + lift);
                Gizmos.DrawLine(start, end);
            }
        }
    }
#endif
}


