using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class StylizedTowerAssets : AssetPostprocessor
{
    private const string Root = "Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower";
    private const string PrefabPath = "Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Legacy/JC_T1_Watchtower_StylizedTower_Legacy.prefab";
    private static bool queued;

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "/Models/", StringComparison.Ordinal))
            return;
        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
        string[] moved, string[] movedFrom, bool didDomainReload)
    {
        bool towerImported = Array.Exists(imported, path => path.StartsWith(Root + "/Models/", StringComparison.Ordinal));
        if (queued || (!didDomainReload && !towerImported) || File.Exists(PrefabPath))
            return;
        queued = true;
        EditorApplication.delayCall += BuildDefaults;
    }

    public static void BuildDefaults()
    {
        queued = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(PrefabPath))
            return;
        foreach (string name in new[] { "Foundation", "Walls", "Top", "Door", "Stairs" })
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{name}.fbx") == null)
                return;

        Directory.CreateDirectory(Root + "/Modules");
        Directory.CreateDirectory("Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/Materials");
        AssetDatabase.Refresh();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject foundation = BuildModule("Foundation", "WallsSocket", null, null, preview);
            GameObject walls = BuildModule("Walls", "TopSocket", "DoorSocket", null, preview);
            GameObject top = BuildModule("Top", null, null, "OccupantSocket", preview);
            GameObject door = BuildModule("Door", null, null, null, preview);
            GameObject stairs = BuildModule("Stairs", null, null, null, preview);
            var root = new GameObject("StylizedTower");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            var tower = root.AddComponent<ModularTower>();
            var settings = new SerializedObject(tower);
            settings.FindProperty("foundationPrefab").objectReferenceValue = foundation.GetComponent<TowerModule>();
            settings.FindProperty("wallsPrefab").objectReferenceValue = walls.GetComponent<TowerModule>();
            settings.FindProperty("topPrefab").objectReferenceValue = top.GetComponent<TowerModule>();
            settings.FindProperty("doorPrefab").objectReferenceValue = door;
            settings.FindProperty("stairsPrefab").objectReferenceValue = stairs;
            settings.ApplyModifiedPropertiesWithoutUndo();
            tower.Rebuild();
            // Fits the existing hex tiles. Component assets retain their one-metre scale.
            root.transform.localScale = Vector3.one * 0.28f;
            var collider = root.AddComponent<CapsuleCollider>();
            const float deckHeight = 3.6625f;
            collider.center = Vector3.up * (deckHeight * 0.5f);
            collider.height = deckHeight;
            collider.radius = 1.35f;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            if (!saved)
                throw new InvalidOperationException("Could not save the stylized tower prefab.");
            AssetDatabase.SaveAssets();
            Debug.Log("Stylized tower ready: " + PrefabPath + ". Five interchangeable modules and a free OccupantSocket.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static GameObject BuildModule(string name, string nextName, string doorName,
        string occupantName, UnityEngine.SceneManagement.Scene preview)
    {
        string path = $"{Root}/Modules/{name}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{name}.fbx");
        var wrapper = new GameObject(name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wrapper, preview);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper.transform);
        model.transform.localPosition = source.transform.localPosition;
        model.transform.localRotation = source.transform.localRotation;
        model.transform.localScale = source.transform.localScale;
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                materials[i] = GetMaterial(materials[i]);
            renderer.sharedMaterials = materials;
        }

        if (nextName != null || doorName != null || occupantName != null)
        {
            var module = wrapper.AddComponent<TowerModule>();
            var settings = new SerializedObject(module);
            settings.FindProperty("nextSocket").objectReferenceValue = CopySocket(model, wrapper.transform, nextName);
            settings.FindProperty("doorSocket").objectReferenceValue = CopySocket(model, wrapper.transform, doorName);
            settings.FindProperty("occupantSocket").objectReferenceValue = CopySocket(model, wrapper.transform, occupantName);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        GameObject result = PrefabUtility.SaveAsPrefabAsset(wrapper, path, out bool saved);
        if (!saved)
            throw new InvalidOperationException("Could not save tower module " + name);
        UnityEngine.Object.DestroyImmediate(wrapper);
        return result;
    }

    private static Transform CopySocket(GameObject model, Transform parent, string name)
    {
        if (name == null)
            return null;
        Transform source = Array.Find(model.GetComponentsInChildren<Transform>(), child => child.name == name);
        if (source == null)
            throw new InvalidOperationException("Missing socket " + name + " in " + model.name);
        var socket = new GameObject(name).transform;
        socket.SetParent(parent, false);
        socket.localPosition = parent.InverseTransformPoint(source.position);
        // Modules and occupants share Unity's upright orientation.
        socket.localRotation = Quaternion.identity;
        return socket;
    }

    private static Material GetMaterial(Material source)
    {
        if (source == null)
            throw new InvalidOperationException("Tower model has a missing material.");
        string path = $"Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/Materials/{source.name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("Universal Render Pipeline/Lit shader is missing.");
        var material = new Material(shader) { name = source.name };
        material.SetColor("_BaseColor", source.color.gamma);
        material.SetFloat("_Smoothness", 0.12f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
