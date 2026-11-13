using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class DioramaSceneSetup
{
    private const string ProfilePath = "Assets/Settings/DioramaSceneProfile.asset";
    private const string GroundMaterialPath = "Assets/Resources/HexTile/DioramaGround.mat";

    [MenuItem("Tools/Tower Defense/Apply Diorama Lighting")]
    public static void ApplyLighting()
    {
        ConfigureLight();
        ConfigureOcclusion();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower Defense/Apply Crisp Contact Shadows")]
    public static void ApplyContactShadows()
    {
        ConfigureShadowDetail(RenderSettings.sun);
        ConfigureOcclusion();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureShadowDetail(Light sun)
    {
        if (sun == null)
            return;
        Undo.RecordObject(sun, "Refine Contact Shadows");
        var data = sun.GetUniversalAdditionalLightData();
        Undo.RecordObject(data, "Refine Contact Shadows");
        data.usePipelineSettings = false;
        sun.shadowBias = .01f;
        sun.shadowNormalBias = .025f;
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (pipeline != null)
        {
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            settings.ApplyModifiedProperties();
        }
    }

    [MenuItem("Tools/Tower Defense/Apply Warm Diorama Lighting")]
    public static void ApplyWarmLighting()
    {
        ConfigureLight();
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile != null)
        {
            var balance = GetEffect<WhiteBalance>(profile);
            balance.temperature.Override(25f);
            var colour = GetEffect<ColorAdjustments>(profile);
            colour.saturation.Override(-6f);
            EditorUtility.SetDirty(balance);
            EditorUtility.SetDirty(colour);
            EditorUtility.SetDirty(profile);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower Defense/Polish Current Scene")]
    public static void Apply()
    {
        HexTile[] tiles = UnityEngine.Object.FindObjectsByType<HexTile>(FindObjectsSortMode.None);
        Camera camera = Camera.main;
        if (tiles.Length == 0 || camera == null)
            throw new InvalidOperationException("Open the hex map scene with its main camera first.");

        Bounds bounds = new Bounds(tiles[0].transform.position, Vector3.zero);
        foreach (HexTile tile in tiles)
        {
            // Older scene instances can retain an empty slot added before the prefab gained one.
            for (int i = tile.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = tile.transform.GetChild(i);
                if (child.TryGetComponent(out HexTowerSlot slot) && slot != tile.TowerSlot && child.childCount == 0)
                    Undo.DestroyObjectImmediate(child.gameObject);
            }
            // Include decoration and tower silhouettes, as well as the generated terrain.
            foreach (Renderer renderer in tile.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
        }
        ConfigureCamera(camera, bounds);
        ConfigureLight();
        ConfigureGround(bounds);
        ConfigureVolume(camera, bounds.center);
        ConfigureMaterials();
        DioramaSurfaceTextures.Apply();
        ConfigureOcclusion();
        TiltShiftSetup.Enable();

        foreach (HexEnemyRoute route in UnityEngine.Object.FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(route, "Set Diorama Unit Scale");
            var settings = new SerializedObject(route);
            settings.FindProperty("monsterHeight").floatValue = .42f;
            settings.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureCamera(Camera camera, Bounds bounds)
    {
        Undo.RecordObjects(new UnityEngine.Object[] { camera, camera.transform }, "Frame Diorama");
        Quaternion rotation = Quaternion.Euler(45f, -12f, 0f);
        Vector3 focus = bounds.center + Vector3.back * (bounds.size.z * .10f);
        const float aspect = 16f / 9f;
        const float fieldOfView = 28f;
        float tangent = Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad);
        float distance = 1f;
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 point = new Vector3(
                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
            Vector3 view = Quaternion.Inverse(rotation) * (point - focus);
            distance = Mathf.Max(distance, Mathf.Abs(view.y) / tangent - view.z);
            distance = Mathf.Max(distance, Mathf.Abs(view.x) / (tangent * aspect) - view.z);
        }
        distance *= .74f;
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        camera.orthographic = false;
        camera.fieldOfView = fieldOfView;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 180f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.30f, .36f, .23f);
        var data = camera.GetUniversalAdditionalCameraData();
        Undo.RecordObject(data, "Set Diorama Camera Effects");
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.dithering = true;
    }

    private static void ConfigureLight()
    {
        Light sun = RenderSettings.sun;
        if (sun == null || sun.type != LightType.Directional)
            sun = Array.Find(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None),
                light => light.type == LightType.Directional && light.name != "Diorama Fill");
        if (sun == null)
        {
            var sunObject = new GameObject("Directional Light");
            sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            Undo.RegisterCreatedObjectUndo(sunObject, "Add Diorama Sun");
        }
        Undo.RecordObjects(new UnityEngine.Object[] { sun, sun.transform }, "Set Diorama Sun");
        sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
        sun.useColorTemperature = false;
        sun.color = new Color(1f, .76f, .43f);
        sun.intensity = 1.8f;
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = 1f;
        sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.High;
        ConfigureShadowDetail(sun);
        GameObject fillObject = GameObject.Find("Diorama Fill");
        if (fillObject == null)
        {
            fillObject = new GameObject("Diorama Fill");
            Undo.RegisterCreatedObjectUndo(fillObject, "Add Diorama Fill Light");
        }
        Light fill = fillObject.GetComponent<Light>();
        if (fill == null)
            fill = Undo.AddComponent<Light>(fillObject);
        Undo.RecordObjects(new UnityEngine.Object[] { fill, fill.transform }, "Set Diorama Fill Light");
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
        fill.color = new Color(1f, .85f, .66f);
        fill.useColorTemperature = false;
        fill.intensity = .11f;
        fill.shadows = LightShadows.None;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.44f, .40f, .32f);
        RenderSettings.ambientEquatorColor = new Color(.29f, .26f, .20f);
        RenderSettings.ambientGroundColor = new Color(.13f, .12f, .10f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = false;
    }

    private static void ConfigureGround(Bounds bounds)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "DioramaGround" };
            material.SetColor("_BaseColor", new Color(.48f, .61f, .25f));
            AssetDatabase.CreateAsset(material, GroundMaterialPath);
        }
        material.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(material);
        GameObject ground = GameObject.Find("Diorama Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Diorama Ground";
            Undo.RegisterCreatedObjectUndo(ground, "Add Diorama Ground");
        }
        Undo.RecordObject(ground.transform, "Size Diorama Ground");
        ground.transform.position = new Vector3(bounds.center.x, -.025f, bounds.center.z);
        ground.transform.localScale = new Vector3(12f, 1f, 12f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = material;
        DioramaSurfaceTextures.ApplyGroundGrass();
    }

    private static void ConfigureVolume(Camera camera, Vector3 focus)
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
        }
        GetEffect<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
        var color = GetEffect<ColorAdjustments>(profile);
        color.postExposure.Override(.2f);
        color.contrast.Override(8f);
        color.saturation.Override(-6f);
        GetEffect<WhiteBalance>(profile).temperature.Override(25f);
        var bloom = GetEffect<Bloom>(profile);
        bloom.intensity.Override(.22f);
        bloom.threshold.Override(1f);
        var vignette = GetEffect<Vignette>(profile);
        vignette.intensity.Override(.20f);
        vignette.smoothness.Override(.75f);
        var depth = GetEffect<DepthOfField>(profile);
        depth.mode.Override(DepthOfFieldMode.Off);
        float focusDistance = Vector3.Dot(focus - camera.transform.position, camera.transform.forward);
        depth.gaussianStart.Override(focusDistance + 7f);
        depth.gaussianEnd.Override(focusDistance + 19f);
        depth.gaussianMaxRadius.Override(.65f);
        depth.highQualitySampling.Override(true);
        foreach (VolumeComponent component in profile.components)
            EditorUtility.SetDirty(component);
        EditorUtility.SetDirty(profile);

        Volume volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
        if (volume == null)
        {
            var volumeObject = new GameObject("Global Volume");
            volume = volumeObject.AddComponent<Volume>();
            Undo.RegisterCreatedObjectUndo(volumeObject, "Add Diorama Effects");
        }
        Undo.RecordObject(volume, "Set Diorama Effects");
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    private static T GetEffect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (!profile.TryGet(out T component))
        {
            component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        return component;
    }

    private static void ConfigureMaterials()
    {
        SetColor("Assets/Resources/HexTile/HexGrass.mat", new Color(.48f, .61f, .25f));
        SetColor("Assets/Resources/HexTile/HexRock.mat", new Color(.56f, .54f, .46f));
        const string texturePath = "Assets/Resources/HexTile/DioramaGrass.asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null)
        {
            const int size = 128;
            texture = new Texture2D(size, size, TextureFormat.RGB24, false)
            {
                name = "DioramaGrass",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            var random = new System.Random(84);
            for (int cellY = 0; cellY < 8; cellY++)
            {
                for (int cellX = 0; cellX < 8; cellX++)
                {
                    float first = .85f + (float)random.NextDouble() * .15f;
                    float second = .85f + (float)random.NextDouble() * .15f;
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            float value = x + y < 16 ? first : second;
                            pixels[(cellY * 16 + y) * size + cellX * 16 + x] = new Color(value, value, value);
                        }
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, texturePath);
        }
        Material grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexGrass.mat");
        grass.SetTexture("_BaseMap", texture);
        grass.SetTextureScale("_BaseMap", Vector2.one * .2f);
        EditorUtility.SetDirty(grass);

        // Match the linear material palette authored in Blender to Unity's colour properties.
        for (int i = 0; i < 6; i++)
            SetColor($"Assets/Towers/Materials/Steen_{i + 1}.mat", new Color(.36f + i * .012f, .335f + i * .012f, .30f + i * .012f).gamma);
        for (int i = 0; i < 4; i++)
            SetColor($"Assets/Towers/Materials/Eikenhout_{i + 1}.mat", new Color(.23f + i * .025f, .115f + i * .016f, .045f + i * .009f).gamma);
        SetColor("Assets/Towers/Materials/Lichte randstenen.mat", new Color(.48f, .455f, .41f).gamma);
        SetColor("Assets/Towers/Materials/Diepe voegen.mat", new Color(.19f, .18f, .17f).gamma);
        SetColor("Assets/Towers/Materials/Koningsblauw.mat", new Color(.018f, .065f, .48f).gamma);
        SetColor("Assets/Towers/Materials/Gesmeed ijzer.mat", new Color(.12f, .14f, .17f).gamma);
    }

    private static void SetColor(string path, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            return;
        Undo.RecordObject(material, "Set Diorama Terrain Palette");
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        material.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(material);
    }

    private static void ConfigureOcclusion()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        if (renderer == null)
            return;
        foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
        {
            if (feature == null || feature.GetType().Name != "ScreenSpaceAmbientOcclusion")
                continue;
            var settings = new SerializedObject(feature);
            settings.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            settings.FindProperty("m_Settings.Radius").floatValue = .09f;
            settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = .85f;
            settings.FindProperty("m_Settings.Downsample").boolValue = false;
            settings.FindProperty("m_Settings.Samples").enumValueIndex = 0;
            settings.ApplyModifiedProperties();
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
        }
    }
}


