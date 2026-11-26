using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the game player, including multiplayer and singleplayer scenes.
public static class BuildHelpers
{
    [MenuItem("Valley TD Tools/Build/Build Test Player")]
    public static void BuildPlayer()
    {
        string output=Path.GetFullPath("Builds/Multiplayer/ValleyDuels.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{MatchSetup.MenuScene,MatchSetup.BoardScene,MultiplayerSceneSetup.Overview,MatchSetup.SoloBoardScene},locationPathName=output,target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.Development
        });
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log("DUEL_PLAYER_BUILD_OK: "+output);
    }
}
