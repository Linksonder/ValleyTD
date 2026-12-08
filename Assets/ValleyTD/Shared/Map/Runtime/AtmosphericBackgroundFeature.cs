using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Static image behind geometry; leaves lighting, reflections and camera controls untouched.</summary>
public sealed class AtmosphericBackgroundFeature : FullScreenPassRendererFeature
{
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var camera = renderingData.cameraData.camera;
        // Do not fill tower purchase previews, reflection probes, or overlay cameras.
        if (camera.cameraType != CameraType.Game || camera.targetTexture != null && camera.name!="Island preview camera" ||
            renderingData.cameraData.renderType != CameraRenderType.Base) return;
        base.AddRenderPasses(renderer, ref renderingData);
    }
}
