using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MatchSetup
{
    public const string MenuScene="Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity";
    public const string BoardScene="Assets/ValleyTD/Shared/Map/Scenes/TowerDefenseMap.unity";
    [MenuItem("Tools/Tower Defense/Multiplayer/Open Setup")]
    public static void Open()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Stop Play Mode before opening multiplayer setup.");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(MenuScene);
    }
    public static void CreateMenu()
    {
        Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Match Session");var session=root.AddComponent<MatchSession>();
        var settings=new SerializedObject(session);
        settings.FindProperty("boardRevision").stringValue=AssetDatabase.GetAssetDependencyHash(BoardScene).ToString();
        settings.ApplyModifiedPropertiesWithoutUndo();
        var background=new GameObject("Lobby Background",typeof(Camera));
        var camera=background.GetComponent<Camera>();camera.depth=-1000;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.075f,.105f,.105f);camera.cullingMask=0;
        if(!EditorSceneManager.SaveScene(scene,MenuScene))throw new Exception("Could not save multiplayer menu");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(MenuScene,true),new EditorBuildSettingsScene(BoardScene,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("DUEL_SETUP_OK: menu plus existing board configured; board scene was not modified.");
    }
    [MenuItem("Tools/Tower Defense/Multiplayer/Build Test Player")]
    public static void BuildPlayer()
    {
        string output=Path.GetFullPath("Builds/Multiplayer/ValleyDuels.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{MenuScene,BoardScene},locationPathName=output,target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.Development
        });
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log("DUEL_PLAYER_BUILD_OK: "+output);
    }
    public static void CreateAndBuild(){CreateMenu();BuildPlayer();}
}


