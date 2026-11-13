using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(HexMap))]
public sealed class HexMapEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var map = (HexMap)target;
        bool inPrefab = EditorUtility.IsPersistent(map) ||
                        PrefabStageUtility.GetPrefabStage(map.gameObject) != null;

        using (new EditorGUI.DisabledScope(inPrefab || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Build Grid"))
                map.BuildGrid();
            if (GUILayout.Button("Build Grid + Borders"))
            {
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                map.BuildGrid();
                SceneryBorderBuilder.Build(map);
                Undo.SetCurrentGroupName("Build Grid And Scenery Borders");
                Undo.CollapseUndoOperations(group);
            }
            if (GUILayout.Button("Generate Borders"))
                SceneryBorderBuilder.Build(map);
            if (GUILayout.Button("Generate Centre River"))
                RiverBuilder.Build(map);
            EditorGUILayout.HelpBox("Borders fit the current grid. Change Scenery Seed for a different arrangement. Generating borders replaces the existing Scenery border.", MessageType.Info);
        }
    }
}
