using UnityEngine;

/// <summary>Editor setup for one test lane and the tower displayed on it.</summary>
[DisallowMultipleComponent]
public sealed class TestLaneSetup : MonoBehaviour
{
    [SerializeField, Tooltip("Drop one or more tiles from this lane here. The first tile with a slot is the default tower position.")]
    private HexTile[] tiles = System.Array.Empty<HexTile>();
    [SerializeField, Tooltip("Optional override when the tower should use a different slot from the first listed tile.")]
    private HexTowerSlot towerSlot;
    [SerializeField] private ModularTower towerPrefab;
    [SerializeField, HideInInspector] private int hitCount;
    [SerializeField, HideInInspector] private int damageDone;
    [SerializeField, HideInInspector] private int killCount;

    public HexTile[] Tiles => tiles;
    public ModularTower TowerPrefab => towerPrefab;
    public int HitCount => hitCount;
    public int DamageDone => damageDone;
    public int KillCount => killCount;

    private void OnEnable() => EnemyHealth.TowerHit += RecordHit;
    private void OnDisable() => EnemyHealth.TowerHit -= RecordHit;

    private void RecordHit(Transform source, int damage, bool killed)
    {
        if (source == null || TowerSlot == null || !source.IsChildOf(TowerSlot.transform)) return;
        hitCount++;
        damageDone += damage;
        if (killed) killCount++;
    }

    public void ResetStatistics()
    {
        hitCount = 0;
        damageDone = 0;
        killCount = 0;
    }
    public HexTowerSlot TowerSlot
    {
        get
        {
            if (towerSlot != null) return towerSlot;
            foreach (HexTile tile in tiles)
                if (tile != null && tile.TowerSlot != null) return tile.TowerSlot;
            return null;
        }
    }
}
