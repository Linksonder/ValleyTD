using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Play-mode only: never writes material, scene, renderer or profile assets.
public sealed class GrassLightingDiagnostics : EditorWindow
{
    Light sun;
    Color sunColor, sky, equator, ground;
    float sunIntensity, ambientIntensity;
    bool temperature, captured;
    bool unlit, noRaised, whiteSun, neutralAmbient, neutralGrade, noPost;
    float sunlight = 1f, ambient = 1f;
    Camera[] cameras;
    bool[] post;
    GameObject volumeObject;
    VolumeProfile profile;

    [MenuItem("Tools/Valley TD/Grass Lighting Diagnostics")]
    static void Open() => GetWindow<GrassLightingDiagnostics>("Grass lighting");

    void OnEnable()
    {
        EditorApplication.playModeStateChanged += PlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Restore;
    }

    void OnDisable()
    {
        Restore();
        EditorApplication.playModeStateChanged -= PlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= Restore;
    }

    void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Restore();
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Enter Play mode, then begin. Compare one control at a time in Game view. Closing this panel, stopping Play mode or recompiling restores the baseline. No assets are saved.", MessageType.Info);
        if (!captured)
        {
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
                if (GUILayout.Button("Begin temporary comparison")) Capture();
            return;
        }
        EditorGUILayout.LabelField("Color space", QualitySettings.activeColorSpace.ToString());
        EditorGUILayout.LabelField("Original sun", sun ? $"{sun.name}: {sunIntensity:0.###}, #{ColorUtility.ToHtmlStringRGB(sunColor)}" : "No directional light");
        EditorGUI.BeginChangeCheck();
        unlit = EditorGUILayout.Toggle("Grass Unlit (same palette)", unlit);
        noRaised = EditorGUILayout.Toggle("Bypass raised brightness", noRaised);
        whiteSun = EditorGUILayout.Toggle("Neutral white sunlight", whiteSun);
        sunlight = EditorGUILayout.Slider("Sun intensity multiplier", sunlight, 0f, 1.25f);
        ambient = EditorGUILayout.Slider("Ambient multiplier", ambient, 0f, 1.25f);
        neutralAmbient = EditorGUILayout.Toggle("Neutral ambient colors", neutralAmbient);
        neutralGrade = EditorGUILayout.Toggle("Neutral grading / no tonemap", neutralGrade);
        noPost = EditorGUILayout.Toggle("Bypass camera post effects", noPost);
        if (EditorGUI.EndChangeCheck()) Apply();
        if (GUILayout.Button("Test white sun -25%")) { whiteSun = true; sunlight = .75f; Apply(); }
        if (GUILayout.Button("Test white sun -40%")) { whiteSun = true; sunlight = .6f; Apply(); }
        if (GUILayout.Button("Reset controls to baseline")) { ResetControls(); Apply(); }
        if (GUILayout.Button("Restore and end comparison")) Restore();
        EditorGUILayout.HelpBox("Lit retains shadows and SSAO. Unlit deliberately removes lighting/AO but keeps procedural patches and raised brightness unless bypassed. Post effects still apply unless bypassed. Ambient scales actual colors as well as intensity because Trilight uses colors. Other fill lights stay unchanged.", MessageType.None);
    }

    void Capture()
    {
        sun = RenderSettings.sun;
        if (!sun) foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.isActiveAndEnabled && light.type == LightType.Directional && (!sun || light.intensity > sun.intensity)) sun = light;
        if (sun) { sunColor = sun.color; sunIntensity = sun.intensity; temperature = sun.useColorTemperature; }
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor;
        ground = RenderSettings.ambientGroundColor; ambientIntensity = RenderSettings.ambientIntensity;
        cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        post = new bool[cameras.Length];
        for (int i = 0; i < cameras.Length; i++)
            if (cameras[i].TryGetComponent<UniversalAdditionalCameraData>(out var data)) post[i] = data.renderPostProcessing;
        captured = true;
        ResetControls();
        Apply();
    }

    void ResetControls()
    {
        unlit = noRaised = whiteSun = neutralAmbient = neutralGrade = noPost = false;
        sunlight = ambient = 1f;
    }

    static Color Neutral(Color value) => new Color(value.grayscale, value.grayscale, value.grayscale, value.a);

    void Apply()
    {
        Shader.SetGlobalFloat("_GrassDiagnosticUnlit", unlit ? 1 : 0);
        Shader.SetGlobalFloat("_GrassDiagnosticNoRaisedLightness", noRaised ? 1 : 0);
        if (sun) { sun.intensity = sunIntensity * sunlight; sun.color = whiteSun ? Color.white : sunColor; sun.useColorTemperature = whiteSun ? false : temperature; }
        RenderSettings.ambientSkyColor = (neutralAmbient ? Neutral(sky) : sky) * ambient;
        RenderSettings.ambientEquatorColor = (neutralAmbient ? Neutral(equator) : equator) * ambient;
        RenderSettings.ambientGroundColor = (neutralAmbient ? Neutral(ground) : ground) * ambient;
        RenderSettings.ambientIntensity = ambientIntensity * ambient;
        for (int i = 0; i < cameras.Length; i++)
            if (cameras[i] && cameras[i].TryGetComponent<UniversalAdditionalCameraData>(out var data)) data.renderPostProcessing = !noPost && post[i];
        if (neutralGrade && !volumeObject)
        {
            volumeObject = new GameObject("Temporary grass grading diagnostic") { hideFlags = HideFlags.HideAndDontSave };
            if (Camera.main && Camera.main.TryGetComponent<UniversalAdditionalCameraData>(out var mainData))
                for (int layer = 0; layer < 32; layer++)
                    if ((mainData.volumeLayerMask.value & (1 << layer)) != 0) { volumeObject.layer = layer; break; }
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = float.MaxValue;
            profile = CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.HideAndDontSave;
            volume.sharedProfile = profile;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0); color.contrast.Override(0); color.saturation.Override(0);
            color.colorFilter.Override(Color.white); color.hueShift.Override(0);
            var balance = profile.Add<WhiteBalance>(true); balance.temperature.Override(0); balance.tint.Override(0);
            var split = profile.Add<SplitToning>(true); split.shadows.Override(Color.gray); split.highlights.Override(Color.gray); split.balance.Override(0);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
        }
        if (volumeObject) volumeObject.SetActive(neutralGrade);
        SceneView.RepaintAll();
    }

    void Restore()
    {
        if (captured)
        {
            ResetControls(); Apply();
            captured = false;
        }
        Shader.SetGlobalFloat("_GrassDiagnosticUnlit", 0);
        Shader.SetGlobalFloat("_GrassDiagnosticNoRaisedLightness", 0);
        if (volumeObject) DestroyImmediate(volumeObject);
        if (profile)
        {
            foreach (var component in profile.components) if (component) DestroyImmediate(component);
            DestroyImmediate(profile);
        }
    }
}
