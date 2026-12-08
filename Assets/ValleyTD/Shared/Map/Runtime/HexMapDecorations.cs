using UnityEngine;

[DisallowMultipleComponent]
public sealed class HexMapDecorations : MonoBehaviour
{
    [Min(0), Tooltip("The same seed, settings, prefabs and coordinates reproduce the layout.")]
    public int seed = 1;

    [Tooltip("Target number of decorations per hex. Zero allows empty hexes.")]
    public Vector2Int decorationsPerCluster = new Vector2Int(0, 8);
    [Tooltip("Random multiplier applied to each prefab's original scale.")]
    public Vector2 decorationScale = new Vector2(.01f, 0.5f);
    [Range(0, 1), Tooltip("Low values make tight clusters; high values spread them out.")]
    public float clusterSpread = .45f;
    [Range(0, 1), Tooltip("How strongly each cluster favors its dominant decoration type.")]
    public float compositionStrength = .75f;

    [Range(0, 10)] public int treeWeight = 4;
    [Range(0, 10)] public int rockWeight = 3;
    [Range(0, 10)] public int flowerWeight = 2;
    [Range(0, 10)] public int grassWeight = 5;

    [Tooltip("Leave a category empty or set its weight to zero to exclude it.")]
    public GameObject[] trees = System.Array.Empty<GameObject>();
    public GameObject[] rocks = System.Array.Empty<GameObject>();
    public GameObject[] flowers = System.Array.Empty<GameObject>();
    public GameObject[] grass = System.Array.Empty<GameObject>();

    // Stable even if the order of the hexes in the hierarchy changes.
    public int GetTileSeed(Vector2Int cell)
        => unchecked(seed ^ cell.x * 73856093 ^ cell.y * 19349663) & int.MaxValue;
}
