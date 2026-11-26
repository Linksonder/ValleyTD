using UnityEngine;

/// <summary>Local wave tuning; preserves the shoreline mask and shared material.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
[AddComponentMenu("Valley TD/River Wave Controls")]
public sealed class RiverWaveControls : MonoBehaviour
{
    [Header("Wave shape")]
    [Tooltip("Larger values leave more space inside each wave cell.")]
    [Range(.5f, 5f)] public float waveSize = 1.54f;
    [Tooltip("Zero connects the caustic cells. Increase to leave separate wave arcs.")]
    [Range(0, .9f)] public float separation = .45f;
    [Tooltip("Lower values leave more dark water between patches of waves.")]
    [Range(0, 1)] public float coverage = .8f;
    [Tooltip("Adds more independent small waves without reconnecting them.")]
    [Range(.5f, 4)] public float waveCount = 1.8f;
    [Tooltip("Zero aligns the wave arcs; one varies their direction independently.")]
    [Range(0, 1)] public float directionVariety = 1f;
    [Range(0, 2)] public float distortion = .45f;
    [Range(.005f, .2f)] public float crestWidth = .045f;
    [Range(.05f, .6f)] public float broadWaveWidth = .25f;
    [Header("Appearance and movement")]
    [Range(0, 1)] public float brightness = .65f;
    [Range(0, 1)] public float speed = .35f;
    [Range(.02f, .5f)] public float noiseScale = .12f;
    [Header("Coast")]
    [Range(.01f, 1.5f)] public float shoreWidth = .28f;
    [Range(0, 1)] public float shoreStrength = .3f;
    [Range(.01f, 1)] public float foamWidth = .055f;
    [Range(.005f, .2f)] public float foamSoftness = .02f;
    [Range(0, 1)] public float coastIrregularity = .8f;
    MaterialPropertyBlock properties;

    void OnEnable() => Apply();
    void OnValidate() { if (isActiveAndEnabled) Apply(); }
    void OnDisable() => Write(false);

    [ContextMenu("Apply wave controls")]
    public void Apply() => Write(true);

    [ContextMenu("Preset: Small varied waves and natural coast")]
    public void SmallWavesPreset()
    {
        waveSize = 1.2f; waveCount = 1.8f; directionVariety = 1;
        separation = .55f; coverage = .85f; distortion = .3f;
        crestWidth = .045f; broadWaveWidth = .25f;
        brightness = .65f; speed = .35f; noiseScale = .12f;
        shoreWidth = .28f; shoreStrength = .3f;
        foamWidth = .055f; foamSoftness = .02f; coastIrregularity = .8f;
        Apply();
    }

    void Write(bool useControls)
    {
        var renderer = GetComponent<MeshRenderer>();
        if (!renderer || !renderer.sharedMaterial || renderer.sharedMaterial.shader.name != "Tower Defense/Flowing River") return;
        if (properties == null) properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        Set(renderer, "_RippleScale", 1 / Mathf.Max(waveSize, .01f), useControls);
        Set(renderer, "_WaveSeparation", separation, useControls);
        Set(renderer, "_WaveCoverage", coverage, useControls);
        Set(renderer, "_WaveDensity", waveCount, useControls);
        Set(renderer, "_DirectionVariety", directionVariety, useControls);
        Set(renderer, "_Distortion", distortion, useControls);
        Set(renderer, "_CausticWidth", crestWidth, useControls);
        Set(renderer, "_CausticBody", broadWaveWidth, useControls);
        Set(renderer, "_RippleStrength", brightness, useControls);
        Set(renderer, "_Speed", speed, useControls);
        Set(renderer, "_NoiseScaleA", noiseScale, useControls);
        Set(renderer, "_NoiseScaleB", noiseScale * (19f / 12), useControls);
        Set(renderer, "_ShoreWidth", shoreWidth, useControls);
        Set(renderer, "_ShoreStrength", shoreStrength, useControls);
        Set(renderer, "_FoamWidth", foamWidth, useControls);
        Set(renderer, "_FoamSoftness", foamSoftness, useControls);
        Set(renderer, "_ShoreBreakup", coastIrregularity, useControls);
        renderer.SetPropertyBlock(properties);
    }

    void Set(MeshRenderer renderer, string name, float value, bool useControls)
    {
        properties.SetFloat(name, useControls ? value : renderer.sharedMaterial.GetFloat(name));
    }
}
