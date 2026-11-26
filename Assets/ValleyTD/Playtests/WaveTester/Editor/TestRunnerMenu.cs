using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class TestRunnerMenu
{
    const string ScenePath = "Assets/ValleyTD/Playtests/WaveTester/Scenes/WaveTesterScene.unity";
    const string Menu = "Tools/Tower Defense/Test Runner/Open Scene";

    [MenuItem(Menu, true)]
    [MenuItem("Tools/Tower Defense/Wave Tester/Open Scene", true)]
    static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(Menu)]
    [MenuItem("Tools/Tower Defense/Wave Tester/Open Scene")]
    static void Open()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath);
        var runner = UnityEngine.Object.FindFirstObjectByType<TestBoardRunner>();
        if (runner != null) Selection.activeGameObject = runner.gameObject;
    }
}

[CustomEditor(typeof(TestBoardRunner))]
internal sealed class TestBoardRunnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("runJson"), new GUIContent("Run JSON"));
        serializedObject.ApplyModifiedProperties();
        var runner = (TestBoardRunner)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Selected Run", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(runner.SetupLabel, EditorStyles.wordWrappedLabel);
        try
        {
            var setup = runner.ReadSetup();
            if (setup == null)
            {
                EditorGUILayout.HelpBox("Press Play once to create the starter JSON, or assign an existing JSON asset above.", MessageType.Info);
                return;
            }
            if (setup.version != 1 || !TestRunScenario.IsSupportedMap(setup.map))
            {
                EditorGUILayout.HelpBox("Expected version 1 and map tower_defense_v2 or tower_defense_map (legacy).", MessageType.Error);
                return;
            }
            int groups = setup.customWave?.Length ?? 0;
            string wave = groups > 0 ? $"Custom wave ({groups} spawn groups)" : $"Game wave {setup.waveNumber}";
            EditorGUILayout.LabelField("Wave", wave);
            EditorGUILayout.LabelField("Map", setup.map == TestRunScenario.MapId ? "Current V2 map" : "Legacy square map");
            EditorGUILayout.LabelField("Seed", setup.seed.ToString());
            EditorGUILayout.LabelField("Towers", (setup.towers?.Length ?? 0).ToString());
            EditorGUILayout.LabelField("Time Limit", $"{setup.maxSeconds:0.##} s");
            EditorGUILayout.HelpBox("Press Play to load the real board, then click Run Wave.", MessageType.Info);
        }
        catch (Exception error)
        {
            EditorGUILayout.HelpBox("Could not read run JSON. " + error.Message, MessageType.Error);
        }
    }
}
