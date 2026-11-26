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
        var map = (HexMapDecorations)target;
        bool inPrefab = EditorUtility.IsPersistent(map) ||
                        PrefabStageUtility.GetPrefabStage(map.gameObject) != null;

        using (new EditorGUI.DisabledScope(inPrefab || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Randomize All Decorations"))
                RandomizeAll(map);
        }
    }

    private static void RandomizeAll(HexMapDecorations map)
    {
        HexTile[] tiles = map.GetComponentsInChildren<HexTile>(true);
        if (tiles.Length == 0)
        {
            Debug.LogWarning("Place Hex Map Decorations on the map parent containing the Hex Tile objects.", map);
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        try
        {
            foreach (HexTile tile in tiles)
            {
                if (tile.IsRiver) continue;
                var decoration = tile.GetComponentInChildren<HexDecorations>(true);
                if (decoration == null)
                {
                    var tileData = new SerializedObject(tile);
                    var rootProperty = tileData.FindProperty("decorationRoot");
                    var root = rootProperty.objectReferenceValue as Transform;
                    if (root == null)
                    {
                        var child = new GameObject("Decorations");
                        Undo.RegisterCreatedObjectUndo(child, UndoAction);
                        child.transform.SetParent(tile.transform, false);
                        child.transform.localPosition = Vector3.up * Mathf.Max(.05f, tileData.FindProperty("height").floatValue);
                        root = child.transform;
                        rootProperty.objectReferenceValue = root;
                        tileData.ApplyModifiedProperties();
                    }
                    decoration = Undo.AddComponent<HexDecorations>(root.gameObject);
                }
                AssignMissingPrefabs(decoration, "trees", "Tree_");
                AssignMissingPrefabs(decoration, "rocks", "Rock_");
                AssignMissingPrefabs(decoration, "flowers", "Flowers_");
                AssignMissingPrefabs(decoration, "grass", "Grass_");
                decoration.Generate(randomize: true);
            }
            EditorSceneManager.MarkSceneDirty(map.gameObject.scene);

            Undo.SetCurrentGroupName(UndoAction);
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }
    private static void AssignMissingPrefabs(HexDecorations decoration, string field, string prefix)
    {
        var data = new SerializedObject(decoration);
        var choices = data.FindProperty(field);
        for (int i = 0; i < choices.arraySize; i++)
            if (choices.GetArrayElementAtIndex(i).objectReferenceValue != null) return;

        const string folder = "Assets/ThirdParty/SimpleNaturePack/Prefabs";
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => System.IO.Path.GetFileName(path).StartsWith(prefix, System.StringComparison.Ordinal))
            .OrderBy(path => path)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
        choices.arraySize = prefabs.Length;
        for (int i = 0; i < prefabs.Length; i++)
            choices.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        data.ApplyModifiedProperties();
    }

}
