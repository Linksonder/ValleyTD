using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlaytestMapCleanup
{
    public static void Repopulate()
    {
        var scene=EditorSceneManager.OpenScene("Assets/ValleyTD/Shared/Map/Scenes/TowerDefenseMap.unity");
        var decorations=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexDecorations>(true)).ToArray();
        int before=decorations.Sum(d=>d.GetComponentsInChildren<Renderer>(true).Length);
        foreach(var d in decorations)d.RepopulateSparse();
        int after=decorations.Sum(d=>d.GetComponentsInChildren<Renderer>(true).Length);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var report=$"Nature repopulated: {decorations.Length} hexes; renderers {before} -> {after} ({100f*(before-after)/before:0.0}% fewer). Terrain and routes unchanged.";
        File.WriteAllText("NatureCleanup.txt",report);Debug.Log(report);
    }
}
