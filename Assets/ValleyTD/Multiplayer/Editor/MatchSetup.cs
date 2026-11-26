using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MatchSetup
{
    public const string MenuScene="Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity";

    public const string SoloBoardScene="Assets/ValleyTD/Singleplayer/Scenes/Singleplayer.unity";
    public const string BoardScene=MultiplayerSceneSetup.Detail;

    public static void CreateMenu()
    {
        Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Match Session");var session=root.AddComponent<MatchSession>();
        var settings=new SerializedObject(session);
        settings.FindProperty("boardScene").stringValue="TowerDefense";
        settings.FindProperty("boardRevision").stringValue=AssetDatabase.GetAssetDependencyHash(BoardScene).ToString();
        settings.ApplyModifiedPropertiesWithoutUndo();
        var background=new GameObject("Lobby Background",typeof(Camera));
        var camera=background.GetComponent<Camera>();camera.depth=-1000;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.075f,.105f,.105f);camera.cullingMask=0;
        if(!EditorSceneManager.SaveScene(scene,MenuScene))throw new Exception("Could not save multiplayer menu");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(MenuScene,true),new EditorBuildSettingsScene(BoardScene,true),new EditorBuildSettingsScene(MultiplayerSceneSetup.Overview,true),new EditorBuildSettingsScene(SoloBoardScene,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("MULTIPLAYER_SETUP_OK: six-player ring with detail and overview scenes.");
    }
    public static void CreateAndBuild(){CreateMenu();BuildHelpers.BuildPlayer();}
}


