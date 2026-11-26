using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Monsters;

public sealed class WaveBalanceWindow : EditorWindow
{
    private WaveSettingsAsset waveAsset;
    private MonsterCatalogAsset catalogAsset;
    private SerializedObject serializedWave;
    private Vector2 scroll;
    private bool showSettings = true;

    [MenuItem("Tools/Tower Defense/Wave Balance")]
    public static void Open() => GetWindow<WaveBalanceWindow>("Wave Balance");

    private void OnEnable()
    {
        LoadAssets();
    }

    private void LoadAssets()
    {
        waveAsset = Resources.Load<WaveSettingsAsset>("Monsters/WaveSettings");
        catalogAsset = Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        serializedWave = waveAsset != null ? new SerializedObject(waveAsset) : null;
    }

    private void OnGUI()
    {
        if (waveAsset == null || catalogAsset == null)
        {
            EditorGUILayout.HelpBox("Could not load Resources/Monsters/WaveSettings or MonsterCatalog.", MessageType.Error);
            if (GUILayout.Button("Retry")) LoadAssets();
            return;
        }

        serializedWave.Update();
        var settings = serializedWave.FindProperty("settings");
        var recipes = settings.FindPropertyRelative("progression");
        var definitions = ReadDefinitions();
        var monsterIds = new List<string>(definitions.Keys);
        monsterIds.Sort(StringComparer.Ordinal);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Wave Balance", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Edit the authored wave recipes and review their total creatures, HP, and potential kill gold. Summaries use base monster stats.", MessageType.Info);

        EditorGUILayout.PropertyField(settings.FindPropertyRelative("useStages"), new GUIContent("Use five-stage match"));
        if(settings.FindPropertyRelative("useStages").boolValue)
        {
            EditorGUILayout.HelpBox("Each stage: 3 attacks, gift, 2 attacks, boss, portal. Wave is a 1-based recipe number from the table below. Seconds sets the attack duration, followed by Preparation. Enemies keep moving and later waves start on schedule. Gift rewards are configurable. Stage 5 is the final stage.", MessageType.Info);
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("stages"), new GUIContent("Stages and rounds"), true);
        }
        EditorGUILayout.PropertyField(serializedWave.FindProperty("maze"),new GUIContent("Maze, inventory and empowerment"),true);
        showSettings = EditorGUILayout.Foldout(showSettings, "Wave settings", true);
        if (showSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("enabled"), new GUIContent("Waves enabled"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("useProgression"), new GUIContent("Use authored progression"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("progressionPackSize"), new GUIContent("Creatures per pack"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("packReleaseSeconds"), new GUIContent("Pack release seconds"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("spawnWindowSeconds"), new GUIContent("Spawn window seconds"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("endlessCountGrowth"), new GUIContent("Endless count growth"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("progressionUnitCap"), new GUIContent("Creature cap"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("healthGrowthPerWave"), new GUIContent("Health growth per wave"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("speedGrowthPerWave"), new GUIContent("Speed growth per wave"));
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space();
        DrawTableHeader();
        for (int wave = 0; wave < recipes.arraySize; wave++)
            DrawRecipe(recipes, wave, monsterIds, definitions);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add wave")) AddWave(recipes, FirstMonster(monsterIds));
        if (GUILayout.Button("Save asset"))
        {
            serializedWave.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndScrollView();

        serializedWave.ApplyModifiedProperties();
    }

    private Dictionary<string, MonsterDefinition> ReadDefinitions()
    {
        var result = new Dictionary<string, MonsterDefinition>(StringComparer.Ordinal);
        foreach (var entry in catalogAsset.Entries)
        {
            if (entry == null) continue;
            var definition = entry.CreateDefinition();
            if (definition != null && !string.IsNullOrEmpty(definition.id))
                result[definition.id] = definition;
        }
        return result;
    }

    private static void DrawTableHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("Wave", GUILayout.Width(50));
        GUILayout.Label("Creatures", GUILayout.Width(80));
        GUILayout.Label("Total HP", GUILayout.Width(90));
        GUILayout.Label("Kill gold", GUILayout.Width(90));
        GUILayout.Label("Recipe");
        EditorGUILayout.EndHorizontal();
    }

    private void DrawRecipe(SerializedProperty recipes, int wave, List<string> monsterIds,
        Dictionary<string, MonsterDefinition> definitions)
    {
        var recipe = recipes.GetArrayElementAtIndex(wave);
        var groups = recipe.FindPropertyRelative("groups");
        long count = 0, health = 0, killGold = 0;
        for (int i = 0; i < groups.arraySize; i++)
        {
            var group = groups.GetArrayElementAtIndex(i);
            int amount = Mathf.Max(0, group.FindPropertyRelative("count").intValue);
            count += amount;
            string id = group.FindPropertyRelative("monsterId").stringValue;
            if (definitions.TryGetValue(id, out var definition))
            {
                health += (long)definition.stats.health * amount;
                killGold += (long)definition.stats.killGold * amount;
            }
        }

        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        EditorGUILayout.LabelField((wave + 1).ToString(), GUILayout.Width(42));
        EditorGUILayout.LabelField(count.ToString(), GUILayout.Width(80));
        EditorGUILayout.LabelField(health.ToString("N0"), GUILayout.Width(90));
        EditorGUILayout.LabelField(killGold.ToString("N0"), GUILayout.Width(90));
        recipe.isExpanded = EditorGUILayout.Foldout(recipe.isExpanded, "Edit recipe", true);
        if (GUILayout.Button("−", GUILayout.Width(24))) RemoveWave(recipes, wave);
        EditorGUILayout.EndHorizontal();

        if (!recipe.isExpanded) return;
        EditorGUI.indentLevel++;
        for (int i = 0; i < groups.arraySize; i++)
            DrawGroup(groups, i, monsterIds);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add creature")) AddGroup(groups, FirstMonster(monsterIds));
        if (GUILayout.Button("Remove last") && groups.arraySize > 0) groups.DeleteArrayElementAtIndex(groups.arraySize - 1);
        EditorGUILayout.EndHorizontal();
        EditorGUI.indentLevel--;
    }

    private static void DrawGroup(SerializedProperty groups, int index, List<string> monsterIds)
    {
        var group = groups.GetArrayElementAtIndex(index);
        var id = group.FindPropertyRelative("monsterId");
        var amount = group.FindPropertyRelative("count");
        int selected = monsterIds.IndexOf(id.stringValue);
        if (selected < 0 && !string.IsNullOrEmpty(id.stringValue))
            EditorGUILayout.HelpBox("Unknown creature ID: " + id.stringValue, MessageType.Warning);
        EditorGUILayout.BeginHorizontal();
        if (monsterIds.Count > 0)
        {
            if (selected < 0)
            {
                var options = new string[monsterIds.Count + 1];
                options[0] = "Choose replacement...";
                monsterIds.CopyTo(options, 1);
                int next = EditorGUILayout.Popup(0, options);
                if (next > 0) id.stringValue = monsterIds[next - 1];
            }
            else
            {
                int next = EditorGUILayout.Popup(selected, monsterIds.ToArray());
                if (next != selected) id.stringValue = monsterIds[next];
            }
        }
        else
        {
            id.stringValue = EditorGUILayout.TextField(id.stringValue);
        }
        amount.intValue = Mathf.Max(1, EditorGUILayout.IntField("Count", amount.intValue, GUILayout.Width(120)));
        EditorGUILayout.EndHorizontal();
    }

    private static void AddWave(SerializedProperty recipes, string firstMonster)
    {
        int index = recipes.arraySize;
        recipes.InsertArrayElementAtIndex(index);
        var groups = recipes.GetArrayElementAtIndex(index).FindPropertyRelative("groups");
        groups.arraySize = 1;
        SetGroup(groups.GetArrayElementAtIndex(0), firstMonster, 1);
    }

    private static void RemoveWave(SerializedProperty recipes, int index)
    {
        recipes.DeleteArrayElementAtIndex(index);
    }

    private static void AddGroup(SerializedProperty groups, string firstMonster)
    {
        int index = groups.arraySize;
        groups.InsertArrayElementAtIndex(index);
        SetGroup(groups.GetArrayElementAtIndex(index), firstMonster, 1);
    }

    private static void SetGroup(SerializedProperty group, string monsterId, int count)
    {
        group.FindPropertyRelative("monsterId").stringValue = monsterId;
        group.FindPropertyRelative("count").intValue = count;
    }

    private static string FirstMonster(List<string> monsterIds) =>
        monsterIds.Count > 0 ? monsterIds[0] : string.Empty;
}
