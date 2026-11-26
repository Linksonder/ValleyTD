using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Rectangular display grids for the tower art workspace only.
public static class TowerArtGridBuilder
{
    public static void Build(HexMap map)
    {
        var settings = new SerializedObject(map);
        var generatedGrid = settings.FindProperty("generatedGrid").objectReferenceValue as Transform;
        var tilePrefab = AssetDatabase.LoadAssetAtPath<HexTile>("Assets/ValleyTD/Shared/Map/Prefabs/HexTile.prefab");
        const int columns = 6, rows = 5, MaxDimension = 32;
        if (tilePrefab == null || !PrefabUtility.IsPartOfPrefabAsset(tilePrefab))
        {
            Debug.LogWarning("Assign a Hex Tile prefab before building the grid.", map);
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
            if (generatedGrid == null || generatedGrid.parent != map.transform)
            {
                var grid = new GameObject("Hex Grid");
                grid.transform.SetParent(map.transform, false);
                Undo.RegisterCreatedObjectUndo(grid, action);
                Undo.RecordObject(map, action);
                generatedGrid = grid.transform;
                settings.FindProperty("generatedGrid").objectReferenceValue = generatedGrid; settings.ApplyModifiedProperties();
            }

            var existing = new Dictionary<Vector2Int, HexTile>();
            for (int index = generatedGrid.childCount - 1; index >= 0; index--)
            {
                Transform child = generatedGrid.GetChild(index);
                if (!child.TryGetComponent(out HexTile tile))
                    continue;

                Vector2Int cell = new SerializedObject(tile).FindProperty("gridPosition").vector2IntValue;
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
                    var tileData = new SerializedObject(tile); tileData.FindProperty("gridPosition").vector2IntValue = cell; tileData.ApplyModifiedProperties();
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

}
