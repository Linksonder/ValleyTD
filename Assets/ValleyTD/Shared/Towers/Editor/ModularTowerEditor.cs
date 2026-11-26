using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ModularTower))]
public sealed class ModularTowerEditor : Editor
{
    bool showModules;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("Tower Gameplay", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("definition"));
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Projectile Visuals", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("projectilePrefab"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("projectilePreset"),new GUIContent("Projectile Preset", "Edit this asset to tune the projectile's appearance, flight and impact. Overrides the launcher's preset when assigned."));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("projectileMuzzle"));

        showModules = EditorGUILayout.Foldout(showModules, "Tower Assembly", true);
        if (showModules)
        {
            EditorGUI.indentLevel++;
            DrawPropertiesExcluding(serializedObject, "m_Script", "definition", "projectilePrefab", "projectilePreset", "projectileMuzzle");
            EditorGUI.indentLevel--;
        }
        serializedObject.ApplyModifiedProperties();
        if (!showModules) return;

        EditorGUILayout.HelpBox("Swap module prefabs, then rebuild. Occupant Prefab accepts a unit or cannon with its origin at its feet. Leave it empty for an open platform.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(target) || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Rebuild Tower"))
                ((ModularTower)target).Rebuild();
        }
    }
}
