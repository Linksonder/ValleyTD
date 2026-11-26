using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Towers;

/// <summary>Imports the approved Wildfang models and registers both towers in the shared shop catalogue.</summary>
[InitializeOnLoad]
public static class WildfangPlayableAssets
{
    private const string Request = ".validation/wildfang-playable.request";
    private const string Result = ".validation/wildfang-playable.result";
    static WildfangPlayableAssets() { EditorApplication.update += Check; }

    private static void Check()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Build(); File.WriteAllText(Result, "OK: Fang Ballista and Falcon Roost are playable."); }
        catch (Exception error) { File.WriteAllText(Result, error.ToString()); Debug.LogException(error); }
    }

    public static void Build()
    {
        var defaults = TowerProgressionSettings.Defaults();
        var catalogue = TowerProgressionAsset.Load();
        var entries = catalogue.Forms.ToList();
        foreach (var kind in new[] { TowerKind.FangBallista, TowerKind.FalconRoost })
        {
            string name = kind.ToString();
            string folder = "Assets/ValleyTD/Shared/Towers/WF_Wildfang/" + name;
            string modelPath = folder + "/Models/" + name + ".fbx";
            string prefabPath = folder + "/" + name + ".prefab";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null) throw new InvalidOperationException("Import the model first: " + modelPath);
            TowerFormDefinition data = defaults.Single(form => form.kind == kind);
            BuildPrefab(source, folder, prefabPath, data);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            string assetPath = folder + "/TowerDefinition.asset";
            TowerFormAsset form = AssetDatabase.LoadAssetAtPath<TowerFormAsset>(assetPath);
            if (form == null) { form = ScriptableObject.CreateInstance<TowerFormAsset>(); AssetDatabase.CreateAsset(form, assetPath); }
            form.Configure(data, prefab);
            EditorUtility.SetDirty(form);
            entries.RemoveAll(item => item != null && item.CreateDefinition().kind == kind);
            entries.Add(form);
        }
        catalogue.Configure(entries.ToArray());
        EditorUtility.SetDirty(catalogue);
        catalogue.CreateSettings().Validate();
        AssetDatabase.SaveAssets();
        foreach (var kind in new[] { TowerKind.FangBallista, TowerKind.FalconRoost })
        {
            var form = catalogue.CreateSettings().Find(kind);
            var prefab = TowerProgressionAsset.LoadPrefab(form.prefabResource);
            if (prefab == null || prefab.GetComponent<ModularTower>() == null ||
                prefab.GetComponent<TowerIdentity>()?.Kind != kind ||
                !TowerProgressionSettings.IsPlayableCard(form.card))
                throw new InvalidOperationException(kind + " is not connected to the shop.");
        }
        VerifyShopPurchases();
        Debug.Log("WILDFANG_PLAYABLE_OK: both models, prefabs and shop definitions are ready.");
    }

    private static void VerifyShopPurchases()
    {
        foreach (var pair in new[] {
            (card: OfferKind.FangBallista, kind: TowerKind.FangBallista),
            (card: OfferKind.FalconRoost, kind: TowerKind.FalconRoost) })
        {
            var cells = Enumerable.Range(0, 8).SelectMany(x => Enumerable.Range(0, 6).Select(y =>
                new BoardDefinition.Cell { x = x, y = y, height = 1,
                    position = new Vector3(x * 1.5f, 0, (y + (x & 1) * .5f) * Mathf.Sqrt(3)) })).ToArray();
            var board = new BoardSimulation(new BoardDefinition(cells, new Vector2Int(0, 0), new Vector2Int(7, 5)),
                new MatchRules { openingFreeRaises = 0, startingGold = 100 }, 1);
            if (!board.Offers.Contains(pair.card)) throw new InvalidOperationException("Shop omitted " + pair.card);
            int cell = Enumerable.Range(0, board.Heights.Length).First(index => board.CanRaise(index));
            board.Offers[0] = OfferKind.RaiseHex;
            board.Sold[0] = false;
            if (!board.Buy(0, cell)) throw new InvalidOperationException("Could not raise purchase cell.");
            board.Offers[0] = pair.card;
            board.Sold[0] = false;
            if (!board.Buy(0, cell) || board.TowerKinds[cell] != pair.kind)
                throw new InvalidOperationException("Could not buy " + pair.card);
        }
    }

    private static void BuildPrefab(GameObject source, string folder, string prefabPath, TowerFormDefinition data)
    {
        Directory.CreateDirectory(folder + "/Materials");
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(data.kind.ToString());
            SceneManager.MoveGameObjectToScene(root, preview);
            var socket = new GameObject("ArrowSocket").transform;
            socket.SetParent(root.transform, false);
            socket.localPosition = new Vector3(0, 1.53f, -.16f);
            var tower = root.AddComponent<ModularTower>();
            var serialized = new SerializedObject(tower);
            serialized.FindProperty("occupantSocket").objectReferenceValue = socket;
            if (data.kind != TowerKind.FangBallista)
                serialized.FindProperty("generatedRoot").objectReferenceValue =
                    AddModel(source, root.transform, data.kind + " Model", folder).transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (data.kind == TowerKind.FangBallista) ConfigureFangBallista(tower, folder);
            var identity = root.AddComponent<TowerIdentity>();
            serialized = new SerializedObject(identity);
            serialized.FindProperty("kind").enumValueIndex = (int)data.kind;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var attack = root.AddComponent<ArrowTower>();
            serialized = new SerializedObject(attack);
            serialized.FindProperty("damage").intValue = data.damage;
            serialized.FindProperty("shotsPerSecond").floatValue = 1f / data.interval;
            serialized.FindProperty("range").intValue = data.range;
            serialized.FindProperty("arrowSpeed").floatValue = data.kind == TowerKind.FangBallista ? 14f : 12f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = Vector3.up * (data.kind == TowerKind.FangBallista ? .68f : .89f);
            collider.height = data.kind == TowerKind.FangBallista ? 1.35f : 1.8f;
            collider.radius = data.kind == TowerKind.FangBallista ? .6f : .72f;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    internal static void ConfigureFangBallista(ModularTower tower, string folder)
    {
        var prefabBase = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/Models/FangBallista Base.fbx");
        var prefabBow = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/Models/FangBallista Bow.fbx");
        if (prefabBase == null || prefabBow == null)
            throw new InvalidOperationException("Import the separate Fang Ballista base and bow models first.");
        var towerData = new SerializedObject(tower);
        var generatedRoot = towerData.FindProperty("generatedRoot");
        var oldModel = generatedRoot.objectReferenceValue as Transform;
        var model = AddModel(prefabBase, tower.transform, "Ballista Base", folder);
        var pivot = new GameObject("Ballista Aim Pivot").transform;
        pivot.SetParent(tower.transform, false);
        pivot.localPosition = new Vector3(0f, 1.178f, -.0496f);
        pivot.localRotation = Quaternion.Euler(0f, 28f, 0f);
        var recoilBody = new GameObject("Bow Recoil").transform;
        recoilBody.SetParent(pivot, false);
        AddModel(prefabBow, recoilBody, "Ballista Bow", folder);
        var socket = tower.OccupantSocket;
        socket.SetParent(pivot, false);
        socket.localPosition = new Vector3(0f, .062f, .68f);
        var weapon = tower.GetComponent<TowerWeaponView>() ?? tower.gameObject.AddComponent<TowerWeaponView>();
        weapon.Configure(pivot, socket);
        var stringObject = new GameObject("Bowstring", typeof(LineRenderer));
        stringObject.transform.SetParent(recoilBody, false);
        var bowstring = stringObject.GetComponent<LineRenderer>();
        bowstring.useWorldSpace = false;
        bowstring.generateLightingData = true;
        bowstring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bowstring.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Materials/Rope.mat");
        bowstring.widthMultiplier = .016f;
        bowstring.positionCount = 3;
        bowstring.SetPositions(new[] { new Vector3(-.49f, .062f, .019f), new Vector3(0f, .023f, .065f),
            new Vector3(.49f, .062f, .019f) });
        weapon.ConfigureBow(bowstring, recoilBody, .34f, .28f);
        generatedRoot.objectReferenceValue = model.transform;
        towerData.ApplyModifiedPropertiesWithoutUndo();
        if (oldModel != null) UnityEngine.Object.DestroyImmediate(oldModel.gameObject);
    }

    private static GameObject AddModel(GameObject source, Transform parent, string name, string folder)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        model.name = name;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                Material imported = materials[index];
                string materialName = imported != null ? imported.name.Replace(" (Instance)", "") : "Wood";
                string materialPath = folder + "/Materials/" + materialName + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = materialName };
                    Color color = imported != null ? imported.color.gamma : new Color(.5f, .3f, .12f);
                    material.SetColor("_BaseColor", color);
                    material.SetFloat("_Smoothness", .08f);
                    if (materialName.Contains("Red")) material.SetFloat("_Cull", 0);
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.enableInstancing = true;
                materials[index] = material;
            }
            renderer.sharedMaterials = materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        return model;
    }
}
