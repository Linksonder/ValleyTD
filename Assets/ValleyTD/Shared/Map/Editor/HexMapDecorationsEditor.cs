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
        HexDecorations[] decorations = map.GetComponentsInChildren<HexDecorations>(true);
        if (decorations.Length == 0)
        {
            Debug.LogWarning("No Hex Decorations components found under this map.", map);
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        try
        {
            foreach (HexDecorations decoration in decorations)
                decoration.Generate(randomize: true);

            Undo.SetCurrentGroupName(UndoAction);
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }
}
