using UnityEngine;
using System;
using System.Collections.Generic;
using ValleyTD.Monsters;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class HexMap : MonoBehaviour
{
[Serializable]
    private sealed class TileMonsterAssignment
    {
        public Vector2Int position;
        public MonsterDefinitionAsset monster;
    }

    [SerializeField] private int scenerySeed = 1347;
    [SerializeField, HideInInspector] private Transform generatedGrid;
    [SerializeField, HideInInspector] private List<TileMonsterAssignment> tileMonsters = new List<TileMonsterAssignment>();

    public int ScenerySeed => scenerySeed;
    private MaterialPropertyBlock disabledProperties;
    public void SetDisabledRendering(bool disabled)
    {
        if(disabledProperties==null)disabledProperties=new MaterialPropertyBlock();
        foreach(var renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.GetPropertyBlock(disabledProperties);
            disabledProperties.SetFloat("_IslandDisabled",disabled?1f:0f);
            renderer.SetPropertyBlock(disabledProperties);
        }
    }

    public bool TryGetWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (generatedGrid == null) return false;
        bool found = false;
        foreach (Transform child in generatedGrid)
        {
            if (!child.gameObject.activeInHierarchy || !child.TryGetComponent(out HexTile tile) || !tile.enabled)
                continue;
            // Terrain only: decorations and towers must not change the pan limits.
            for (int side = 0; side < HexTile.SideCount; side++)
            {
                Vector3 corner = HexTile.CornerPosition(side);
                Vector3 bottom = child.TransformPoint(corner);
                Vector3 top = child.TransformPoint(corner + Vector3.up * tile.SurfaceHeight);
                if (!found) { bounds = new Bounds(bottom, Vector3.zero); found = true; }
                bounds.Encapsulate(bottom);
                bounds.Encapsulate(top);
            }
        }
        return found;
    }
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (generatedGrid == null)
            return;

        Gizmos.color = new Color(0.85f, 0.94f, 0.67f, 0.65f);
        foreach (Transform child in generatedGrid)
        {
            if (!child.TryGetComponent(out HexTile tile))
                continue;

            Vector3 lift = Vector3.up * (tile.SurfaceHeight + 0.01f);
            for (int side = 0; side < HexTile.SideCount; side++)
            {
                Vector3 start = child.TransformPoint(HexTile.CornerPosition(side) + lift);
                Vector3 end = child.TransformPoint(HexTile.CornerPosition((side + 1) % HexTile.SideCount) + lift);
                Gizmos.DrawLine(start, end);
            }
        }
    }
#endif
}


