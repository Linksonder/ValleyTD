using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Monsters;

[CustomEditor(typeof(TestLaneUnitSpawner))]
public sealed class TestLaneUnitSpawnerEditor : Editor
{
    internal sealed class Choice { public string label; public GameObject prefab; }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("route"));
        var selected = serializedObject.FindProperty("unitPrefab");
        var choices = GetChoices(selected.objectReferenceValue as GameObject);
        int current = choices.FindIndex(choice => choice.prefab == selected.objectReferenceValue);
        int next = EditorGUILayout.Popup("Unit Prefab", Mathf.Max(0, current), choices.Select(choice => choice.label).ToArray());
        if (next != current) selected.objectReferenceValue = choices[next].prefab;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Wave", EditorStyles.boldLabel);
        var mixed = serializedObject.FindProperty("oneOfEachFactionUnit");
        var loop = serializedObject.FindProperty("loopingGuardianWave");
        EditorGUILayout.PropertyField(loop);
        if (!loop.boolValue) EditorGUILayout.PropertyField(mixed);
        if (loop.boolValue || !mixed.boolValue) EditorGUILayout.PropertyField(serializedObject.FindProperty("unitCount"));
        foreach (string field in new[] { "spawnInterval", "moveSpeed", "unitHeight", "animationSpeed", "spawnOnPlay" })
            EditorGUILayout.PropertyField(serializedObject.FindProperty(field));
        serializedObject.ApplyModifiedProperties();

        var spawner = (TestLaneUnitSpawner)target;
        using (new EditorGUI.DisabledScope(!Application.isPlaying || spawner.Route == null || spawner.UnitPrefab == null))
        {
            if (GUILayout.Button("Spawn Wave")) spawner.SpawnWave();
            if (GUILayout.Button("Spawn One")) spawner.SpawnOne();
            if (GUILayout.Button("Clear Units")) spawner.ClearUnits();
        }
        if (Application.isPlaying)
        {
            Repaint();
            EditorGUILayout.LabelField("Active units", spawner.ActiveUnitCount.ToString());
            if (spawner.IsSpawning) EditorGUILayout.LabelField("Wave", "Spawning");
        }
    }

    internal static List<Choice> GetChoices(GameObject current)
    {
        var result = new List<Choice> { new Choice { label = "None" } };
        var paths = new HashSet<string>();
        void Add(GameObject prefab, string label)
        {
            if (prefab == null) return;
            string path = AssetDatabase.GetAssetPath(prefab);
            if (paths.Add(path)) result.Add(new Choice { label = label, prefab = prefab });
        }

        var catalogue = Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if (catalogue != null)
            foreach (MonsterDefinitionAsset entry in catalogue.Entries.Where(entry => entry != null))
                Add(entry.Prefab, "CATALOGUE / " + entry.name + " (" + entry.Id + ")");

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ValleyTD/Shared/Monsters" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Add(AssetDatabase.LoadAssetAtPath<GameObject>(path), "OTHER / " + System.IO.Path.GetFileNameWithoutExtension(path));
        }
        if (current != null) Add(current, "CURRENT / " + current.name);
        result.Sort(1, result.Count - 1, Comparer<Choice>.Create((a, b) => string.CompareOrdinal(a.label, b.label)));
        return result;
    }
}
