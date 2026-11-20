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
