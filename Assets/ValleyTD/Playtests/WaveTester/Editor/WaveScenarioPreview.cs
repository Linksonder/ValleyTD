using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Towers;

// Scene-view preview only. Generated objects are never saved to the scene or prefab.
[InitializeOnLoad]
internal static class WaveScenarioPreview
{
    static GameObject preview;
    static HexMap source;
    static string signature;
    static double nextRefresh;
    internal static string Error { get; private set; }

    static WaveScenarioPreview()
    {
        EditorApplication.update += Refresh;
        AssemblyReloadEvents.beforeAssemblyReload += Clear;
        EditorApplication.quitting += Clear;
        EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode) Clear(); };
    }

    static void Clear()
    {
        if (preview != null) UnityEngine.Object.DestroyImmediate(preview);
        if (source != null) SceneVisibilityManager.instance.Show(source.gameObject, true);
        preview = null;
        source = null;
        signature = null;
        Error = null;
    }

    static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.timeSinceStartup < nextRefresh) return;
        nextRefresh = EditorApplication.timeSinceStartup + .5;
        var runner = UnityEngine.Object.FindObjectsByType<TestBoardRunner>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.gameObject.scene.IsValid() && item.gameObject.scene.isLoaded);
        if (runner == null) { if (source != null || preview != null) Clear(); return; }
        var map = runner.gameObject.scene.GetRootGameObjects()
            .Where(root => root != preview).SelectMany(root => root.GetComponentsInChildren<HexMap>())
            .FirstOrDefault();
        if (map == null) { Clear(); return; }
        string next = null;
        try
        {
            var setup = runner.ReadSetup();
            if (setup == null) { Clear(); return; }
            next = runner.GetInstanceID() + ":" + JsonUtility.ToJson(setup) + ":" +
                AssetDatabase.GetAssetDependencyHash(TowerDefenseMapGenerator.StandardPrefab);
            if (source == map && signature == next && (preview != null || Error != null)) return;
            Clear();
            source = map;
            signature = next;
            var progression = TowerProgressionAsset.Load();
            var definition = setup.BuildBoard(SceneBoardDefinition.Read(map, map.GetComponent<HexEnemyRoute>()), progression.CreateSettings());
            preview = UnityEngine.Object.Instantiate(map.gameObject);
            preview.name = "Scenario preview (not saved)";
            SceneManager.MoveGameObjectToScene(preview, runner.gameObject.scene);
            foreach (var tile in preview.GetComponentsInChildren<HexTile>(true))
            {
                var data = new SerializedObject(tile);
                var position = data.FindProperty("gridPosition").vector2IntValue;
                int index = definition.Index(position.x, position.y);
                if (index < 0) continue;
                data.FindProperty("height").floatValue = definition.Cells[index].height;
                data.ApplyModifiedPropertiesWithoutUndo();
                tile.enabled = false;
                tile.enabled = true;
                var slot = tile.TowerSlot.transform;
                foreach (Transform child in slot.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
                if (!definition.Cells[index].tower) continue;
                var placement = setup.towers.First(tower => tower.x == position.x && tower.y == position.y);
                var form = progression.Forms.First(entry => entry.CreateDefinition().id == placement.towerId);
                var model = UnityEngine.Object.Instantiate(form.Prefab, slot, false);
                model.name = placement.towerId;
                foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            }
            foreach (var item in preview.GetComponentsInChildren<Transform>(true))
                item.gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave | HideFlags.NotEditable;
            SceneVisibilityManager.instance.Hide(map.gameObject, true);
            SceneView.RepaintAll();
        }
        catch (Exception error)
        {
            Clear();
            source = map;
            signature = next;
            Error = error.Message;
        }
    }
}