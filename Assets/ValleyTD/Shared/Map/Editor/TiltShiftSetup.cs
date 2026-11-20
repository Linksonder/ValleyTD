using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class TiltShiftSetup
{
    private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
    private const string MaterialPath = "Assets/Settings/TiltShift.mat";
    private const string FeatureName = "Diorama Tilt Shift";

    [MenuItem("Tools/Tower Defense/View/Enable Tilt Shift")]
    public static void Enable()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        Shader shader = Shader.Find("Tower Defense/Diorama Tilt Shift");
        if (renderer == null || shader == null)
            throw new InvalidOperationException("The PC renderer or tilt-shift shader is missing.");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "TiltShift" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        FullScreenPassRendererFeature feature = null;
        foreach (ScriptableRendererFeature candidate in renderer.rendererFeatures)
            if (candidate is FullScreenPassRendererFeature fullScreen && candidate.name == FeatureName)
                feature = fullScreen;
        if (feature == null)
        {
            feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            feature.name = FeatureName;
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);
        }
        feature.passMaterial = material;
        feature.fetchColorBuffer = true;
        feature.requirements = ScriptableRenderPassInput.None;
        feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
        feature.SetActive(true);
        feature.Create();
        // Avoid stacking the earlier optical blur with the adjustable screen-space effect.
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DioramaSceneProfile.asset");
        if (profile != null && profile.TryGet(out DepthOfField depth))
        {
            depth.mode.Override(DepthOfFieldMode.Off);
            EditorUtility.SetDirty(depth);
        }
        EditorUtility.SetDirty(feature);
        EditorUtility.SetDirty(renderer);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower Defense/View/Disable Tilt Shift")]
    public static void Disable()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
            return;
        foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
        {
            if (feature == null || feature.name != FeatureName)
                continue;
            feature.SetActive(false);
            EditorUtility.SetDirty(feature);
        }
        AssetDatabase.SaveAssets();
    }
}
