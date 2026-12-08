using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Shows the gameplay road in this art study without starting a match.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(HexMap))]
public sealed class DioramaRoadPreview : MonoBehaviour
{
    [SerializeField] private Vector2Int[] route = System.Array.Empty<Vector2Int>();
    [SerializeField, Range(1f, 2f)] private float previewRenderScale = 1.5f;
    [SerializeField] private UniversalRenderPipelineAsset lightingPipeline;
    private UniversalRenderPipelineAsset previewPipeline;
    private RenderPipelineAsset previousPipeline;
    [SerializeField] private Material roadSurface;
    private BoardVisual visual;
    private bool dirty;

    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;

    private void LateUpdate()
    {
        UpdatePreviewRendering();
        visual?.RefreshRoadMaterial(roadSurface);
        if (!dirty) return;
        dirty = false;
        if (visual == null) visual = new BoardVisual(GetComponent<HexMap>());
        visual.ApplyRoadPreview(route, roadSurface);
        // Tiles finish setting their coordinates during OnEnable. Build the mask afterwards.
        foreach (var shoreline in GetComponentsInChildren<HexWaterShoreline>())
            shoreline.Rebuild();
    }

    private void OnDisable()
    {
        visual?.DisposeMazeTerrain();
        visual = null;
        RestoreRendering();
    }
    private void UpdatePreviewRendering()
    {
        if (SceneManager.GetActiveScene() != gameObject.scene)
        {
            RestoreRendering();
            return;
        }
        var source = lightingPipeline != null ? lightingPipeline : GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (previewPipeline == null && source != null)
        {
            previousPipeline = QualitySettings.renderPipeline;
            previewPipeline = Instantiate(source);
            previewPipeline.name = "Art diorama supersampled preview";
            previewPipeline.hideFlags = HideFlags.HideAndDontSave;
            previewPipeline.renderScale = previewRenderScale;
            previewPipeline.msaaSampleCount = 8;
            QualitySettings.renderPipeline = previewPipeline;
        }
    }

    private void RestoreRendering()
    {
        if (previewPipeline == null) return;
        if (QualitySettings.renderPipeline == previewPipeline)
            QualitySettings.renderPipeline = previousPipeline;
        if (Application.isPlaying) Destroy(previewPipeline); else DestroyImmediate(previewPipeline);
        previewPipeline = null;
    }
}
