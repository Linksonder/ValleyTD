using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(TestLaneOrchestrator))]
public sealed class TestLaneOrchestratorEditor : Editor
{
    private bool showExisting;

    private void OnEnable() => EditorApplication.update += RepaintWhilePlaying;
    private void OnDisable() => EditorApplication.update -= RepaintWhilePlaying;
    private void RepaintWhilePlaying()
    {
        if (!Application.isPlaying) return;
        Repaint();
        SceneView.RepaintAll();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("templateLane"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("laneCount"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("laneSpacing"));
        DrawTowerSelector(serializedObject.FindProperty("towerPrefab"), "New Lane Tower");
        DrawUnitSelector(serializedObject.FindProperty("unitPrefab"), "New Lane Monster");
        serializedObject.ApplyModifiedProperties();

        var orchestrator = (TestLaneOrchestrator)target;
        EditorGUILayout.HelpBox("Empty selections copy the template. These choices affect only lanes created after you click the button.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || orchestrator.TemplateLane == null))
        {
            if (GUILayout.Button("Create Missing Lanes")) CreateMissingLanes(orchestrator);
            if (GUILayout.Button("Create One Lane Per Tower")) CreateOneLanePerTower(orchestrator);
        }

        showExisting = EditorGUILayout.Foldout(showExisting, "Existing Lanes (" + orchestrator.Lanes.Count + ")", true);
        if (showExisting)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("lanes"), true);
            serializedObject.ApplyModifiedProperties();
            foreach (TestLaneSetup lane in orchestrator.Lanes)
                if (lane != null) DrawExistingLane(lane);
        }

        if (!Application.isPlaying) return;
        EditorGUILayout.Space();
        if (GUILayout.Button("Start Run (Reset + Spawn All)")) orchestrator.StartRun();
        if (GUILayout.Button("Export CSV Report")) ExportReport(orchestrator);
        if (GUILayout.Button("Start Wave In All Test Lanes")) orchestrator.SpawnAllWaves();
        if (GUILayout.Button("Spawn One In Every Lane")) orchestrator.SpawnOnePerLane();
        if (GUILayout.Button("Clear All Units")) orchestrator.ClearAllUnits();
        DrawLeaderboard(orchestrator);
    }

    private static void DrawTowerSelector(SerializedProperty field, string label)
    {
        var current = field.objectReferenceValue as ModularTower;
        var choices = TestLaneSetupEditor.GetChoices(current);
        int selected = choices.FindIndex(choice => choice.prefab == current);
        int next = EditorGUILayout.Popup(label, Mathf.Max(0, selected), choices.Select(choice => choice.label).ToArray());
        if (next != selected) field.objectReferenceValue = choices[next].prefab;
    }

    private static void DrawUnitSelector(SerializedProperty field, string label)
    {
        var current = field.objectReferenceValue as GameObject;
        var choices = TestLaneUnitSpawnerEditor.GetChoices(current);
        int selected = choices.FindIndex(choice => choice.prefab == current);
        int next = EditorGUILayout.Popup(label, Mathf.Max(0, selected), choices.Select(choice => choice.label).ToArray());
        if (next != selected) field.objectReferenceValue = choices[next].prefab;
    }

    private static void DrawExistingLane(TestLaneSetup lane)
    {
        EditorGUILayout.LabelField(lane.name, EditorStyles.boldLabel);
        var laneData = new SerializedObject(lane);
        laneData.Update();
        var towerField = laneData.FindProperty("towerPrefab");
        var before = towerField.objectReferenceValue;
        DrawTowerSelector(towerField, "Tower");
        laneData.ApplyModifiedProperties();
        if (towerField.objectReferenceValue != before && lane.TowerSlot != null)
        {
            if (Application.isPlaying) lane.TowerSlot.ReplaceTowerRuntime(lane.TowerPrefab);
            else lane.TowerSlot.ReplaceTower(lane.TowerPrefab);
        }
        var spawner = lane.GetComponent<TestLaneUnitSpawner>();
        if (spawner == null) return;
        var spawnerData = new SerializedObject(spawner);
        spawnerData.Update();
        var mixed = spawnerData.FindProperty("oneOfEachFactionUnit");
        var loop = spawnerData.FindProperty("loopingGuardianWave");
        EditorGUILayout.PropertyField(loop);
        if (!loop.boolValue) EditorGUILayout.PropertyField(mixed);
        DrawUnitSelector(spawnerData.FindProperty("unitPrefab"), loop.boolValue || mixed.boolValue ? "Spawn One" : "Monster");
        spawnerData.ApplyModifiedProperties();
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Hits", lane.HitCount.ToString());
            EditorGUILayout.LabelField("Damage", lane.DamageDone.ToString());
            EditorGUILayout.LabelField("Kills", lane.KillCount.ToString());
            if (GUILayout.Button("Reset Stats")) lane.ResetStatistics();
        }
        EditorGUILayout.Space();
    }

    private static void ExportReport(TestLaneOrchestrator orchestrator)
    {
        string path = EditorUtility.SaveFilePanel("Save lane report", Application.dataPath, "test-lane-report", "csv");
        if (string.IsNullOrEmpty(path)) return;
        var ranked = orchestrator.ActiveLanes().ToList();
        var csv = new StringBuilder("lane,tower,monster,hits,damage,kills,active_units,spawning\n");
        foreach (TestLaneSetup lane in ranked)
        {
            var spawner = lane.GetComponent<TestLaneUnitSpawner>();
            string tower = lane.TowerSlot != null && lane.TowerSlot.Tower != null ? lane.TowerSlot.Tower.name : "";
            string monster = spawner != null && spawner.UnitPrefab != null ? spawner.UnitPrefab.name : "";
            csv.Append(Csv(lane.name)).Append(',').Append(Csv(tower)).Append(',').Append(Csv(monster)).Append(',')
               .Append(lane.HitCount).Append(',').Append(lane.DamageDone).Append(',').Append(lane.KillCount).Append(',')
               .Append(spawner != null ? spawner.ActiveUnitCount : 0).Append(',')
               .Append(spawner != null && spawner.IsSpawning ? "true" : "false").Append('\n');
        }
        if (ranked.Count > 0)
        {
            csv.Append("TOTAL,,,").Append(ranked.Sum(lane => lane.HitCount)).Append(',')
               .Append(ranked.Sum(lane => lane.DamageDone)).Append(',')
               .Append(ranked.Sum(lane => lane.KillCount)).Append("\n");
            csv.Append("AVERAGE,,,").Append(ranked.Average(lane => lane.HitCount).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
               .Append(ranked.Average(lane => lane.DamageDone).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
               .Append(ranked.Average(lane => lane.KillCount).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append("\n");
        }
        File.WriteAllText(path, csv.ToString(), Encoding.UTF8);
        Debug.Log("Lane report saved to " + path, orchestrator);
    }

    private static string Csv(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

    private static void DrawLeaderboard(TestLaneOrchestrator orchestrator)
    {
        var ranked = orchestrator.ActiveLanes().OrderByDescending(lane => lane.DamageDone)
            .ThenByDescending(lane => lane.KillCount).ToList();
        if (ranked.Count == 0) return;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Leaderboard (damage)", EditorStyles.boldLabel);
        for (int i = 0; i < ranked.Count; i++)
        {
            TestLaneSetup lane = ranked[i];
            EditorGUILayout.LabelField($"{i + 1}. {lane.name}: {lane.DamageDone} dmg  |  {lane.HitCount} hits  |  {lane.KillCount} kills");
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Totals: {ranked.Sum(lane => lane.DamageDone)} dmg  |  {ranked.Sum(lane => lane.HitCount)} hits  |  {ranked.Sum(lane => lane.KillCount)} kills");
        EditorGUILayout.LabelField($"Averages/lane: {ranked.Average(lane => lane.DamageDone):F1} dmg  |  {ranked.Average(lane => lane.HitCount):F1} hits  |  {ranked.Average(lane => lane.KillCount):F1} kills");
    }

    private void OnSceneGUI()
    {
        if (!Application.isPlaying) return;
        var orchestrator = (TestLaneOrchestrator)target;
        foreach (TestLaneSetup lane in orchestrator.ActiveLanes())
        {
            if (lane.TowerSlot == null || lane.TowerSlot.Tower == null) continue;
            Vector3 position = lane.TowerSlot.Tower.transform.position + Vector3.up * 3f;
            Handles.Label(position, $"{lane.name}\n{lane.DamageDone} dmg | {lane.HitCount} hits | {lane.KillCount} kills");
        }
    }

    private static void CreateMissingLanes(TestLaneOrchestrator orchestrator)
    {
        var template = orchestrator.TemplateLane;
        if (!IsValidTemplate(orchestrator, template)) return;

        var lanes = orchestrator.Lanes.Where(lane => lane != null).Distinct().ToList();
        if (!lanes.Contains(template)) lanes.Insert(0, template);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Create Test Lanes");
        Undo.RecordObject(orchestrator, "Create Test Lanes");
        for (int index = lanes.Count; index < orchestrator.LaneCount; index++)
        {
            TestLaneSetup lane = CreateLaneClone(orchestrator, template, index, orchestrator.TowerPrefab);
            if (lane == null)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("The cloned lane lost an internal route or tower-slot reference.", orchestrator);
                return;
            }
            lanes.Add(lane);
        }
        SaveLanes(orchestrator, lanes);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(orchestrator.gameObject.scene);
    }

    private static void CreateOneLanePerTower(TestLaneOrchestrator orchestrator)
    {
        var template = orchestrator.TemplateLane;
        if (!IsValidTemplate(orchestrator, template)) return;

        var lanes = orchestrator.Lanes.Where(lane => lane != null).Distinct().ToList();
        if (!lanes.Contains(template)) lanes.Insert(0, template);
        var representedTowers = new HashSet<ModularTower>(lanes.Select(lane => lane.TowerPrefab));
        var missingTowers = TestLaneSetupEditor.GetChoices(null)
            .Where(choice => choice.prefab != null && !representedTowers.Contains(choice.prefab))
            .Select(choice => choice.prefab)
            .ToList();
        if (missingTowers.Count == 0)
        {
            Debug.Log("Every available tower already has a test lane.", orchestrator);
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Create One Test Lane Per Tower");
        Undo.RecordObject(orchestrator, "Create One Test Lane Per Tower");
        foreach (ModularTower towerPrefab in missingTowers)
        {
            TestLaneSetup lane = CreateLaneClone(orchestrator, template, lanes.Count, towerPrefab);
            if (lane == null)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("The cloned lane lost an internal route or tower-slot reference.", orchestrator);
                return;
            }
            lanes.Add(lane);
        }
        SaveLanes(orchestrator, lanes);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(orchestrator.gameObject.scene);
    }

    private static bool IsValidTemplate(TestLaneOrchestrator orchestrator, TestLaneSetup template)
    {
        if (template == null)
        {
            Debug.LogWarning("Assign a test lane template before creating lanes.", orchestrator);
            return false;
        }
        var spawner = template.GetComponent<TestLaneUnitSpawner>();
        if (!EditorUtility.IsPersistent(template) && template.gameObject.scene == orchestrator.gameObject.scene &&
            spawner != null && spawner.Route != null &&
            template.TowerSlot != null && spawner.Route.transform.IsChildOf(template.transform) &&
            template.TowerSlot.transform.IsChildOf(template.transform) &&
            (template.Tiles == null || !template.Tiles.Any(tile => tile != null && !tile.transform.IsChildOf(template.transform))))
            return true;

        Debug.LogWarning("The template must contain its route, spawner, tower slot and assigned tiles.", template);
        return false;
    }

    private static TestLaneSetup CreateLaneClone(TestLaneOrchestrator orchestrator, TestLaneSetup template,
        int index, ModularTower towerPrefab)
    {
        var clone = Object.Instantiate(template.gameObject, template.transform.parent);
        clone.name = "TestLane" + (index + 1);
        clone.transform.SetPositionAndRotation(template.transform.position + orchestrator.LaneSpacing * index,
                                               template.transform.rotation);
        Undo.RegisterCreatedObjectUndo(clone, "Create Test Lane");
        var lane = clone.GetComponent<TestLaneSetup>();
        var unitSpawner = clone.GetComponent<TestLaneUnitSpawner>();
        if (lane == null || unitSpawner == null || unitSpawner.Route == null ||
            !unitSpawner.Route.transform.IsChildOf(clone.transform) || lane.TowerSlot == null ||
            !lane.TowerSlot.transform.IsChildOf(clone.transform))
            return null;

        if (towerPrefab != null)
        {
            var data = new SerializedObject(lane);
            data.FindProperty("towerPrefab").objectReferenceValue = towerPrefab;
            data.ApplyModifiedProperties();
            lane.TowerSlot.ReplaceTower(towerPrefab);
        }
        if (orchestrator.UnitPrefab != null)
        {
            var data = new SerializedObject(unitSpawner);
            data.FindProperty("unitPrefab").objectReferenceValue = orchestrator.UnitPrefab;
            data.ApplyModifiedProperties();
        }
        return lane;
    }

    private static void SaveLanes(TestLaneOrchestrator orchestrator, List<TestLaneSetup> lanes)
    {
        var settings = new SerializedObject(orchestrator);
        var list = settings.FindProperty("lanes");
        list.arraySize = lanes.Count;
        for (int index = 0; index < lanes.Count; index++) list.GetArrayElementAtIndex(index).objectReferenceValue = lanes[index];
        settings.ApplyModifiedProperties();
    }
}
