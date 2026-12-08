using UnityEngine;
using ValleyTD.Match;

// Shows the gameplay road in this art study without starting a match.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(HexMap))]
public sealed class DioramaRoadPreview : MonoBehaviour
{
    [SerializeField] private Vector2Int[] route = System.Array.Empty<Vector2Int>();
    private BoardVisual visual;
    private bool dirty;

    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;

    private void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        if (visual == null) visual = new BoardVisual(GetComponent<HexMap>());
        visual.ApplyRoadPreview(route);
    }

    private void OnDisable()
    {
        visual?.DisposeMazeTerrain();
        visual = null;
    }
}
