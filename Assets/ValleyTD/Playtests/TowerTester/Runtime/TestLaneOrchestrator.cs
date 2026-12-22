using System.Collections.Generic;
using UnityEngine;

/// <summary>Creates and controls independent copies of a configured test lane.</summary>
[DisallowMultipleComponent]
public sealed class TestLaneOrchestrator : MonoBehaviour
{
    [SerializeField] private TestLaneSetup templateLane;
    [SerializeField, Range(1, 32)] private int laneCount = 10;
    [SerializeField] private Vector3 laneSpacing = new Vector3(7.5f, 0f, 0f);
    [SerializeField, Tooltip("Applied to newly created lanes; leave empty to copy the template tower.")]
    private ModularTower towerPrefab;
    [SerializeField, Tooltip("Applied to newly created lanes; leave empty to copy the template unit.")]
    private GameObject unitPrefab;
    [SerializeField] private List<TestLaneSetup> lanes = new List<TestLaneSetup>();

    public TestLaneSetup TemplateLane => templateLane;
    public int LaneCount => laneCount;
    public Vector3 LaneSpacing => laneSpacing;
    public ModularTower TowerPrefab => towerPrefab;
    public GameObject UnitPrefab => unitPrefab;
    public IReadOnlyList<TestLaneSetup> Lanes => lanes;

    private void Start()
    {
        if (templateLane == null || !templateLane.TryGetComponent(out TestLaneUnitSpawner spawner)) return;
        var route = spawner.Route;
        if (route == null || route.SpawnTile == null || route.GoalTile == null) return;
        var grid = route.SpawnTile.transform.parent;
        var tiles = grid.GetComponentsInChildren<HexTile>();
        if (tiles.Length % 5 != 0 || tiles.Length < 20 || route.GoalTile.transform.parent != grid) return;
        int length = tiles.Length / 5;

        // Keep the existing spawn, exit and tower objects when reshaping the template lane.
        var cells = new HexTile[5,length];
        cells[0,0] = route.SpawnTile;
        cells[4,length-1] = route.GoalTile;
        var free = new Queue<HexTile>();
        foreach (var tile in tiles)
        {
            if (tile == route.SpawnTile || tile == route.GoalTile) continue;
            var position = tile.GridPosition;
            int row = position.y + (position.x == 3 ? 1 : 0);
            bool onRidge = position.x == 1 && row >= 0 && row < length-1 ||
                           position.x == 3 && row > 0 && row < length;
            if (tile.TowerSlot != null && tile.TowerSlot.Tower != null && onRidge && cells[position.x,row] == null)
                cells[position.x,row] = tile;
            else free.Enqueue(tile);
        }
        for (int x=0; x<5; x++)
        for (int y=0; y<length; y++)
        {
            cells[x,y] ??= free.Dequeue();
            // Odd columns sit half a hex higher. Extend the return bend below row zero.
            cells[x,y].SetGridPosition(new Vector2Int(x,x==3 ? y-1 : y));
        }
        for (int x=0; x<5; x++)
        for (int y=0; y<length; y++)
        {
            bool path = x%2 == 0 || (x==1 && y==length-1) || (x==3 && y==0);
            var slot = cells[x,y].TowerSlot;
            cells[x,y].ApplyViewHeight(path ? 1f : slot != null && slot.Tower != null ? 2f : 1.55f);
        }
        if (Camera.main != null && Camera.main.TryGetComponent(out MapCameraController camera))
        {
            var center = grid.TransformPoint(new Vector3(3f,1f,(length-1)*Mathf.Sqrt(3f)*.5f));
            var angle = Quaternion.Euler(60f,-90f,0);
            float size = Mathf.Max(5f, (length*Mathf.Sqrt(3f)*.5f+1.8f) / Camera.main.aspect);
            camera.SetInspectionView(center - angle * Vector3.forward * 20f, angle, size);
        }
    }

    private IEnumerable<TestLaneUnitSpawner> Spawners()
    {
        var visited = new HashSet<TestLaneSetup>();
        if (templateLane != null) visited.Add(templateLane);
        foreach (TestLaneSetup lane in lanes) if (lane != null) visited.Add(lane);
        foreach (TestLaneSetup lane in visited)
            if (lane.isActiveAndEnabled && lane.TryGetComponent(out TestLaneUnitSpawner spawner)) yield return spawner;
    }

    public IEnumerable<TestLaneSetup> ActiveLanes()
    {
        var visited = new HashSet<TestLaneSetup>();
        if (templateLane != null) visited.Add(templateLane);
        foreach (TestLaneSetup lane in lanes) if (lane != null) visited.Add(lane);
        foreach (TestLaneSetup lane in visited) if (lane.isActiveAndEnabled) yield return lane;
    }

    public void StartRun()
    {
        if (!Application.isPlaying) return;
        foreach (TestLaneUnitSpawner spawner in Spawners()) spawner.ClearUnits();
        foreach (TestLaneSetup lane in ActiveLanes()) lane.ResetStatistics();
        foreach (TestLaneUnitSpawner spawner in Spawners()) spawner.SpawnWave();
    }

    public void SpawnAllWaves()
    {
        if (!Application.isPlaying) return;
        foreach (TestLaneUnitSpawner spawner in Spawners()) spawner.SpawnWave();
    }

    public void SpawnOnePerLane()
    {
        if (!Application.isPlaying) return;
        foreach (TestLaneUnitSpawner spawner in Spawners()) spawner.SpawnOne();
    }

    public void ClearAllUnits()
    {
        if (!Application.isPlaying) return;
        foreach (TestLaneUnitSpawner spawner in Spawners()) spawner.ClearUnits();
    }
}
