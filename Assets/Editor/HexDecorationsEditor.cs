using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(HexDecorations))]
public sealed class HexDecorationsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var decorations = (HexDecorations)target;
        bool inPrefab = EditorUtility.IsPersistent(decorations) ||
                        PrefabStageUtility.GetPrefabStage(decorations.gameObject) != null;
        if (inPrefab)
            EditorGUILayout.HelpBox("Select a Decorations object in the scene to generate a layout.", MessageType.Info);

        using (new EditorGUI.DisabledScope(inPrefab || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Generate from Seed"))
                decorations.Generate(randomize: false);
            if (GUILayout.Button("Randomize"))
                decorations.Generate(randomize: true);
        }
    }
}
