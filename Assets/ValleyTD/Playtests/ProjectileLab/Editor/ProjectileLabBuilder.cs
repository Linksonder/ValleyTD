using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.ProjectileLab;

public static class ProjectileLabBuilder
{
    public const string ScenePath = "Assets/ValleyTD/Playtests/ProjectileLab/Scenes/ProjectileLab.unity";
    const string PresetFolder = "Assets/ValleyTD/Playtests/ProjectileLab/Draft Presets";

    [MenuItem("Tools/Tower Defense/Projectile Lab")]
    public static void Open()
    {
        if (Application.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath);
            return;
        }
        Build();
    }

    public static void Build()
    {
        System.IO.Directory.CreateDirectory(PresetFolder);
        System.IO.Directory.CreateDirectory("Assets/ValleyTD/Playtests/ProjectileLab/Scenes");
        AssetDatabase.Refresh();
        var arrow = Preset("01 Arrow", ProjectilePreset.Shape.Arrow, new Color(.9f, .65f, .22f), .2f);
        Preset("02 Energy Laser", ProjectilePreset.Shape.Beam, Color.cyan, .08f);
        Preset("03 Energy Orb", ProjectilePreset.Shape.Orb, new Color(.25f, .5f, 1f), .35f);
        var spore = Preset("04 Spore", ProjectilePreset.Shape.Orb, new Color(.5f, .9f, .2f), .25f);
        var cannon = Preset("05 Cannonball", ProjectilePreset.Shape.Orb, new Color(.5f, .3f, .15f), .4f);
        var cleave = Preset("06 Cleaving Arrow", ProjectilePreset.Shape.Arrow, new Color(1f, .5f, .1f), .45f);
        // Initial defaults only; existing assets are preserved by Preset().
        Initialize(spore, .5f, .5f, 0f);
        Initialize(cannon, 2f, 1.4f, 0f);
        Initialize(cleave, 0f, .5f, 3f);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lab = new GameObject("Projectile Lab - select to tune").AddComponent<ProjectileLabController>();
        lab.preset = AssetDatabase.LoadAssetAtPath<ProjectilePreset>(PresetFolder + "/07 Spore Mortar.asset") ?? arrow;
        lab.moveTarget = false;
        var ground = Primitive("Ground", PrimitiveType.Cube, new Vector3(0f, -.15f, 0f), new Vector3(14f, .3f, 16f));
        Primitive("Placeholder turret base", PrimitiveType.Cylinder, new Vector3(0f, .5f, -4f), new Vector3(1.3f, .5f, 1.3f));
        var pivot = new GameObject("Turret aim pivot").transform;
        pivot.position = new Vector3(0f, 1.2f, -4f);
        var barrel = Primitive("Placeholder barrel", PrimitiveType.Cube, Vector3.zero, new Vector3(.3f, .3f, 1.2f));
        barrel.transform.SetParent(pivot, false);
        barrel.transform.localPosition = new Vector3(0f, 0f, .5f);
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(pivot, false);
        muzzle.localPosition = new Vector3(0f, 0f, 1.15f);
        var unit = Primitive("Target dummy - replace visual with unit prefab", PrimitiveType.Capsule,
            new Vector3(0f, 1f, 4f), Vector3.one);
        lab.target = unit.transform;
        lab.muzzle = muzzle;
        lab.turretPivot = pivot;
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(10f, 11f, -12f);
        camera.transform.LookAt(Vector3.zero);
        camera.GetComponent<Camera>().backgroundColor = new Color(.06f, .08f, .12f);
        camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        var light = new GameObject("Directional Light", typeof(Light));
        light.GetComponent<Light>().type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = lab.gameObject;
        Debug.Log("Projectile Lab created: " + ScenePath);
    }

    static ProjectilePreset Preset(string name, ProjectilePreset.Shape shape, Color color, float size)
    {
        string path = PresetFolder + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<ProjectilePreset>(path);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<ProjectilePreset>();
        asset.shape = shape; asset.color = color; asset.size = size;
        AssetDatabase.CreateAsset(asset, path);
        newlyCreated.Add(asset);
        return asset;
    }
    static readonly System.Collections.Generic.HashSet<ProjectilePreset> newlyCreated = new System.Collections.Generic.HashSet<ProjectilePreset>();
    static void Initialize(ProjectilePreset asset, float arc, float impact, float continuation)
    {
        if (!newlyCreated.Remove(asset)) return;
        asset.arcHeight = arc; asset.impactRadius = impact; asset.continueDistance = continuation;
        EditorUtility.SetDirty(asset);
    }
    static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name; go.transform.position = position; go.transform.localScale = scale;
        return go;
    }
}
