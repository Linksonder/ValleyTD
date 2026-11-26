using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Multiplayer layout only. Terrain is authored in the shared map prefab.
public static class MultiplayerSceneSetup
{
    public const string Detail = "Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity";
    public const string Overview = "Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefenseOverview.unity";

    public static void ConfigureOverviewCamera()
    {
        var scene = EditorSceneManager.OpenScene(Overview);
        var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()).First();
        var settings = camera.GetComponent<RingOverviewCameraPose>();
        if (settings == null) settings = camera.gameObject.AddComponent<RingOverviewCameraPose>();
        settings.Apply(camera, false, V2RingOverview.OuterRadius);
        EditorSceneManager.SaveScene(scene);
    }

    //Tool to setup the 3 board gameplay scene from the shared map prefab. 
    // The gameplay scene is not a prefab because it contains board-specific terrain and overview camera settings.
    //Not used often but can be used to restore or generate the boards if layout changes!
    [MenuItem("Valley TD Tools/Multiplayer/Rebuild Gameplay Scene")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TowerDefenseMapGenerator.StandardPrefab);
        if (prefab == null || prefab.GetComponent<HexMap>() == null || prefab.GetComponent<HexEnemyRoute>() == null)
            throw new InvalidOperationException("The shared map prefab needs HexMap and HexEnemyRoute components.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Detail);
        var oldMaps = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HexMap>(true)).ToArray();
        var original = oldMaps.Single(map => map.GetComponent<NeighbourBoardMarker>() == null);
        var oldDetail = original.GetComponent<V2DetailScene>();
        if (oldDetail == null || oldDetail.neighbours == null || oldDetail.neighbours.Length != 2 ||
            oldDetail.neighbours.Any(map => map == null) || oldMaps.Length != 3)
            throw new InvalidOperationException("The gameplay scene needs its main board and two configured neighbours.");
        var ordered = new[] { original, oldDetail.neighbours[0], oldDetail.neighbours[1] };
        var replacements = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
        var maps = new HexMap[3];
        for (int i = 0; i < ordered.Length; i++)
        {
            var old = ordered[i];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = old.name;
            instance.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            instance.transform.localScale = old.transform.localScale;
            instance.SetActive(old.gameObject.activeSelf);
            maps[i] = instance.GetComponent<HexMap>();
            if (i > 0) instance.AddComponent<NeighbourBoardMarker>();
            instance.GetComponent<HexEnemyRoute>().enabled = old.GetComponent<HexEnemyRoute>().enabled;
            replacements.Add(old, maps[i]);
            replacements.Add(old.gameObject, instance);
            replacements.Add(old.transform, instance.transform);
            replacements.Add(old.GetComponent<HexEnemyRoute>(), instance.GetComponent<HexEnemyRoute>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<HexEnemyRoute>());
        }
        var detail = maps[0].gameObject.AddComponent<V2DetailScene>();
        EditorUtility.CopySerialized(oldDetail, detail);
        detail.neighbours = new[] { maps[1], maps[2] };
        replacements.Add(oldDetail, detail);
        // Keep camera and other scene-level references pointing at the replacement boards.
        var oldRoots = new HashSet<GameObject>(oldMaps.Select(map => map.gameObject));
        foreach (var root in scene.GetRootGameObjects().Where(root => !oldRoots.Contains(root)))
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            if (component == null) continue;
            var data = new SerializedObject(component);
            var property = data.GetIterator();
            bool changed = false;
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null) continue;
                if (!replacements.TryGetValue(property.objectReferenceValue, out var replacement)) continue;
                property.objectReferenceValue = replacement;
                changed = true;
            }
            if (changed) data.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (var old in ordered)
        {
            // Preserve any layout links still parented to a board by an older scene.
            foreach (Transform child in old.transform.Cast<Transform>().ToArray())
                if (child.name == "Portal connection") child.SetParent(null, true);
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        foreach (var camera in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MapCameraController>(true)))
            camera.SetMap(maps[0]);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save gameplay scene.");
        Debug.Log("MULTIPLAYER_SCENE_REBUILT: three shared map prefab instances; terrain and overview preserved.");
    }
}