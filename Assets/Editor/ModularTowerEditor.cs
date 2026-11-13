using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ModularTower))]
public sealed class ModularTowerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("Swap module prefabs, then rebuild. Occupant Prefab accepts a unit or cannon with its origin at its feet. Leave it empty for an open platform.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(target) || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Rebuild Tower"))
                ((ModularTower)target).Rebuild();
        }
    }
}
