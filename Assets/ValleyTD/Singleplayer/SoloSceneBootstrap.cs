using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class SoloSceneBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartDirectSoloScene()
    {
        var scene = SceneManager.GetActiveScene();
        if ((scene.name != "TowerDefenseMap" && scene.name != "TowerDefenseMapV2" && scene.name != "TowerDefenseV2") || Object.FindFirstObjectByType<MatchSession>() != null) return;
        if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<TowerShop>(true) != null)) return;

        var session = new GameObject("Solo Match Session").AddComponent<MatchSession>();
        session.StartDirectSolo(scene);
    }
}
