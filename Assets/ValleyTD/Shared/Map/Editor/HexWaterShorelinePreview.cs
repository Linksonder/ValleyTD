using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class HexWaterShorelinePreview
{
    static HexWaterShorelinePreview()
    {
        EditorSceneManager.sceneOpened += SceneOpened;
        EditorApplication.delayCall += Refresh;
    }

    static void SceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) HexWaterShoreline.AttachInScene(scene);
    }

    [MenuItem("Tools/Tower Defense/Water/Rebuild Shoreline Preview")]
    public static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            HexWaterShoreline.AttachInScene(scene);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var shoreline in root.GetComponentsInChildren<HexWaterShoreline>()) shoreline.Rebuild();
        }
        SceneView.RepaintAll();
    }
}
