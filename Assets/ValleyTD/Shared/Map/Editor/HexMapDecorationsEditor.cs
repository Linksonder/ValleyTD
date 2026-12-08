using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(HexMapDecorations))]
public sealed class HexMapDecorationsEditor : Editor
{
    private const string UndoAction = "Randomize All Hex Decorations";

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
        Field("seed");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Clusters", EditorStyles.boldLabel);
        Range("decorationsPerCluster", "Decorations per cluster", 0, 12, true);
        Range("decorationScale", "Decoration scale", .01f, .5f, false);
        Field("clusterSpread");
        Field("compositionStrength");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Composition weights", EditorStyles.boldLabel);
        Field("treeWeight"); Field("rockWeight"); Field("flowerWeight"); Field("grassWeight");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Prefabs", EditorStyles.boldLabel);
        Field("trees"); Field("rocks"); Field("flowers"); Field("grass");
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space();
        var map = (HexMapDecorations)target;
        bool inPrefab = EditorUtility.IsPersistent(map) ||
                        PrefabStageUtility.GetPrefabStage(map.gameObject) != null;
        using (new EditorGUI.DisabledScope(inPrefab || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Generate from Seed")) GenerateAll(map, false);
            if (GUILayout.Button("Randomize All Decorations")) GenerateAll(map, true);
        }
    }

    private void Field(string name)
        => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);

    private void Range(string name, string label, float lower, float upper, bool integer)
    {
        SerializedProperty property = serializedObject.FindProperty(name);
        Vector2 values = integer ? (Vector2)property.vector2IntValue : property.vector2Value;
        float min = Mathf.Clamp(values.x, lower, upper);
        float max = Mathf.Clamp(values.y, min, upper);
        EditorGUILayout.LabelField(label, integer ? $"{min:0} - {max:0}" : $"{min:0.00} - {max:0.00}");
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.MinMaxSlider(ref min, ref max, lower, upper);
        if (!EditorGUI.EndChangeCheck()) return;
        if (integer) property.vector2IntValue = new Vector2Int(Mathf.RoundToInt(min), Mathf.RoundToInt(max));
        else property.vector2Value = new Vector2(min, max);
    }

    private static void GenerateAll(HexMapDecorations map, bool randomize)
    {
        if (!map.trees.Concat(map.rocks).Concat(map.flowers).Concat(map.grass)
            .Any(p => p != null && PrefabUtility.IsPartOfPrefabAsset(p)))
        {
            Debug.LogWarning("Assign at least one decoration prefab before generating.", map);
            return;
        }
        HexTile[] tiles = map.GetComponentsInChildren<HexTile>(true);
        if (tiles.Length == 0)
        {
            Debug.LogWarning("Place Hex Map Decorations on the map parent containing the hexes.", map);
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoAction);
        try
        {
            if (randomize)
            {
                Undo.RecordObject(map, UndoAction);
                int nextSeed;
                do nextSeed = System.Guid.NewGuid().GetHashCode() & int.MaxValue;
                while (nextSeed == map.seed);
                map.seed = nextSeed;
                PrefabUtility.RecordPrefabInstancePropertyModifications(map);
            }

            foreach (HexTile tile in tiles)
            {
                var decoration = tile.GetComponentInChildren<HexDecorations>(true);
                if (tile.IsRiver)
                {
                    if (decoration != null) decoration.ClearGenerated();
                    continue;
                }
                var data = new SerializedObject(tile);
                if (decoration == null)
                {
                    var rootProperty = data.FindProperty("decorationRoot");
                    var root = rootProperty.objectReferenceValue as Transform;
                    if (root == null)
                    {
                        var child = new GameObject("Decorations");
                        child.transform.SetParent(tile.transform, false);
                        child.transform.localPosition = Vector3.up * Mathf.Max(.05f, data.FindProperty("height").floatValue);
                        Undo.RegisterCreatedObjectUndo(child, UndoAction);
                        root = child.transform;
                        rootProperty.objectReferenceValue = root;
                        data.ApplyModifiedProperties();
                    }
                    decoration = Undo.AddComponent<HexDecorations>(root.gameObject);
                }
                Vector2Int cell = data.FindProperty("gridPosition").vector2IntValue;
                decoration.Generate(map, map.GetTileSeed(cell));
            }

            EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
