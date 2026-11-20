using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Monsters;

[CustomEditor(typeof(HexMap))]
public sealed class HexMapEditor : Editor
{
    private MonsterDefinitionAsset[] monsterChoices = Array.Empty<MonsterDefinitionAsset>();
    private string[] monsterLabels = Array.Empty<string>();

    private void OnEnable()
    {
        RefreshMonsterChoices();
    }

    public override void OnInspectorGUI()
    {
        var map = (HexMap)target;
        bool inPrefab = EditorUtility.IsPersistent(map) ||
                        PrefabStageUtility.GetPrefabStage(map.gameObject) != null;

        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "tileMonsters");

        using (new EditorGUI.DisabledScope(inPrefab || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            DrawTileMonsterAssignments();

            if (GUILayout.Button("Build Grid"))
            {
                serializedObject.ApplyModifiedProperties();
                map.BuildGrid();
            }
            if (GUILayout.Button("Build Grid + Borders"))
            {
                serializedObject.ApplyModifiedProperties();
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                map.BuildGrid();
                SceneryBorderBuilder.Build(map);
                Undo.SetCurrentGroupName("Build Grid And Scenery Borders");
                Undo.CollapseUndoOperations(group);
            }
            if (GUILayout.Button("Place Monsters on Tiles"))
            {
                serializedObject.ApplyModifiedProperties();
                PlaceMonsters(map);
            }
            if (GUILayout.Button("Generate Borders"))
            {
                serializedObject.ApplyModifiedProperties();
                SceneryBorderBuilder.Build(map);
            }
            if (GUILayout.Button("Generate Centre River"))
            {
                serializedObject.ApplyModifiedProperties();
                RiverBuilder.Build(map);
            }
            EditorGUILayout.HelpBox("Borders fit the current grid. Change Scenery Seed for a different arrangement. Generating borders replaces the existing Scenery border.", MessageType.Info);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawTileMonsterAssignments()
    {
        var assignments = serializedObject.FindProperty("tileMonsters");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Monster per tile", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Choose one creature for each hex. Refresh reloads the catalog and preserves choices for existing coordinates. Place Monsters creates or replaces the scene visuals.", MessageType.Info);

        if (GUILayout.Button("Refresh Monster List"))
        {
            RefreshMonsterChoices();
            SyncAssignments(assignments);
        }

        if (monsterChoices.Length == 0)
        {
            EditorGUILayout.HelpBox("No creatures found. Add them to Resources/Monsters/MonsterCatalog, then refresh.", MessageType.Warning);
            return;
        }

        EditorGUILayout.LabelField(assignments.arraySize + " tile assignments", EditorStyles.miniLabel);
        for (int i = 0; i < assignments.arraySize; i++)
        {
            var assignment = assignments.GetArrayElementAtIndex(i);
            var position = assignment.FindPropertyRelative("position").vector2IntValue;
            var monster = assignment.FindPropertyRelative("monster");
            int selected = Array.IndexOf(monsterChoices, monster.objectReferenceValue);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Hex ({position.x}, {position.y})", GUILayout.Width(100));
            if (selected < 0)
            {
                var options = new string[monsterLabels.Length + 1];
                options[0] = monster.objectReferenceValue == null ? "Choose creature..." : "Missing creature";
                Array.Copy(monsterLabels, 0, options, 1, monsterLabels.Length);
                int next = EditorGUILayout.Popup(0, options);
                if (next > 0) monster.objectReferenceValue = monsterChoices[next - 1];
            }
            else
            {
                int next = EditorGUILayout.Popup(selected, monsterLabels);
                if (next != selected) monster.objectReferenceValue = monsterChoices[next];
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void RefreshMonsterChoices()
    {
        var catalog = Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if (catalog == null)
        {
            monsterChoices = Array.Empty<MonsterDefinitionAsset>();
            monsterLabels = Array.Empty<string>();
            return;
        }

        monsterChoices = catalog.Entries.Where(entry => entry != null && entry.Prefab != null)
            .OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
        monsterLabels = monsterChoices.Select(entry =>
        {
            var definition = entry.CreateDefinition();
            return definition == null || string.IsNullOrEmpty(definition.displayName)
                ? entry.Id
                : definition.displayName + " (" + entry.Id + ")";
        }).ToArray();
    }

    private void SyncAssignments(SerializedProperty assignments)
    {
        var previous = new Dictionary<Vector2Int, MonsterDefinitionAsset>();
        for (int i = 0; i < assignments.arraySize; i++)
        {
            var entry = assignments.GetArrayElementAtIndex(i);
            var position = entry.FindPropertyRelative("position").vector2IntValue;
            previous[position] = entry.FindPropertyRelative("monster").objectReferenceValue as MonsterDefinitionAsset;
        }

        int columns = Mathf.Clamp(serializedObject.FindProperty("columns").intValue, 1, 32);
        int rows = Mathf.Clamp(serializedObject.FindProperty("rows").intValue, 1, 32);
        assignments.arraySize = columns * rows;
        for (int x = 0; x < columns; x++)
        for (int y = 0; y < rows; y++)
        {
            int index = x * rows + y;
            var entry = assignments.GetArrayElementAtIndex(index);
            var position = new Vector2Int(x, y);
            entry.FindPropertyRelative("position").vector2IntValue = position;
            var monster = entry.FindPropertyRelative("monster");
            if (previous.TryGetValue(position, out var existing))
                monster.objectReferenceValue = existing;
            else if (monsterChoices.Length > 0)
                monster.objectReferenceValue = monsterChoices[0];
            else
                monster.objectReferenceValue = null;
        }
        serializedObject.ApplyModifiedProperties();
    }

    private static void PlaceMonsters(HexMap map)
    {
        var mapData = new SerializedObject(map);
        var grid = mapData.FindProperty("generatedGrid").objectReferenceValue as Transform;
        if (grid == null)
        {
            Debug.LogWarning("Build the hex grid before placing monsters.", map);
            return;
        }

        var tiles = new Dictionary<Vector2Int, HexTile>();
        foreach (Transform child in grid)
        {
            if (!child.TryGetComponent(out HexTile tile)) continue;
            var tileData = new SerializedObject(tile);
            var position = tileData.FindProperty("gridPosition").vector2IntValue;
            tiles[position] = tile;
        }

        var assignments = mapData.FindProperty("tileMonsters");
        var placements = new List<(HexTile tile, MonsterDefinitionAsset monster)>();
        for (int i = 0; i < assignments.arraySize; i++)
        {
            var assignment = assignments.GetArrayElementAtIndex(i);
            var position = assignment.FindPropertyRelative("position").vector2IntValue;
            var monster = assignment.FindPropertyRelative("monster").objectReferenceValue as MonsterDefinitionAsset;
            if (monster == null || monster.Prefab == null || !tiles.TryGetValue(position, out var tile))
            {
                Debug.LogWarning($"Cannot place monster on hex ({position.x}, {position.y}). Check the assignment and generated grid.", map);
                return;
            }
            placements.Add((tile, monster));
        }
        if (placements.Count == 0)
        {
            Debug.LogWarning("Refresh the monster list and assign a creature to each tile first.", map);
            return;
        }

        const string action = "Place Monsters on Hex Tiles";
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(action);
        try
        {
            foreach (var placement in placements)
            {
                Transform oldDisplay = placement.tile.transform.Find("Monster Display");
                if (oldDisplay != null) Undo.DestroyObjectImmediate(oldDisplay.gameObject);

                var display = new GameObject("Monster Display");
                display.transform.SetParent(placement.tile.transform, false);
                Undo.RegisterCreatedObjectUndo(display, action);

                var instance = PrefabUtility.InstantiatePrefab(placement.monster.Prefab, display.transform) as GameObject;
                if (instance == null) throw new InvalidOperationException("Could not instantiate creature prefab: " + placement.monster.Id);
                instance.name = placement.monster.Id;
                var tileData = new SerializedObject(placement.tile);
                float height = tileData.FindProperty("height").floatValue;
                instance.transform.localPosition = Vector3.up * height;
                instance.transform.localRotation = Quaternion.identity;

                var presentation = placement.monster.CreatePresentation();
                float offset = MonsterVisualPreparation.Prepare(instance, null, .33f, presentation != null ? presentation.heightScale : 1f);
                instance.transform.localPosition += Vector3.up * offset;
                Undo.RegisterCreatedObjectUndo(instance, action);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }
}
