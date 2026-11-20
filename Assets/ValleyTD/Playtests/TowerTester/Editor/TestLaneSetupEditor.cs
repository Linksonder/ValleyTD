using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Towers;

[CustomEditor(typeof(TestLaneSetup))]
public sealed class TestLaneSetupEditor : Editor
{
    internal sealed class Choice { public string label; public ModularTower prefab; }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("tiles"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("towerSlot"));
        var selected = serializedObject.FindProperty("towerPrefab");
        var choices = GetChoices(selected.objectReferenceValue as ModularTower);
        int current = choices.FindIndex(choice => choice.prefab == selected.objectReferenceValue);
        int next = EditorGUILayout.Popup("Tower Prefab", Mathf.Max(0, current), choices.Select(choice => choice.label).ToArray());
        bool changed = next != current;
        if (changed) selected.objectReferenceValue = choices[next].prefab;
        serializedObject.ApplyModifiedProperties();

        var lane = (TestLaneSetup)target;
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.ObjectField("Resolved Slot", lane.TowerSlot, typeof(HexTowerSlot), true);
        bool canApply = lane.TowerSlot != null;
        using (new EditorGUI.DisabledScope(!canApply))
            if (GUILayout.Button("Apply Tower To Lane") || changed && canApply)
            {
                if (Application.isPlaying) lane.TowerSlot.ReplaceTowerRuntime(lane.TowerPrefab);
                else lane.TowerSlot.ReplaceTower(lane.TowerPrefab);
            }
        if (lane.TowerSlot == null)
            EditorGUILayout.HelpBox("Assign a Tower Slot, or add a tile with a Tower Slot as the first entry in Tiles.", MessageType.Info);
    }

    internal static List<Choice> GetChoices(ModularTower current)
    {
        var result = new List<Choice> { new Choice { label = "None (empty slot)" } };
        var paths = new HashSet<string>();
        void Add(GameObject objectPrefab, string label)
        {
            if (objectPrefab == null || !objectPrefab.TryGetComponent(out ModularTower tower)) return;
            string path = AssetDatabase.GetAssetPath(objectPrefab);
            if (paths.Add(path)) result.Add(new Choice { label = label, prefab = tower });
        }
        var catalogue = Resources.Load<TowerProgressionAsset>("Towers/Justicars/Progression");
        if (catalogue != null)
            foreach (TowerFormAsset form in catalogue.Forms.Where(form => form != null))
            {
                var definition = form.CreateDefinition();
                Add(form.Prefab, TowerPresentation.TraitName(definition.trait) + " / " + definition.name);
            }
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ValleyTD/Shared/Towers", "Assets/ValleyTD/Shared/Resources/Towers" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Add(AssetDatabase.LoadAssetAtPath<GameObject>(path), "OTHER / " + System.IO.Path.GetFileNameWithoutExtension(path));
        }
        if (current != null) Add(current.gameObject, "CURRENT / " + current.name);
        result.Sort(1, result.Count - 1, Comparer<Choice>.Create((a, b) => string.CompareOrdinal(a.label, b.label)));
        return result;
    }
}
