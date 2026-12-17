using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Spawns a finite test wave along a HexEnemyRoute.</summary>
[DisallowMultipleComponent]
public sealed class TestLaneUnitSpawner : MonoBehaviour
{
    [Header("Lane")]
    [SerializeField] private HexEnemyRoute route;
    [SerializeField] private GameObject unitPrefab;

    [Header("Wave")]
    [SerializeField, Min(1)] private int unitCount = 10;
    [SerializeField, Min(0.01f)] private float spawnInterval = 0.5f;
    [SerializeField, Min(0.01f)] private float moveSpeed = 1f;
    [SerializeField, Min(0.1f)] private float unitHeight = 0.85f;
    [SerializeField, Min(0.1f)] private float animationSpeed = 1f;
    [SerializeField] private bool spawnOnPlay;

    private readonly List<GameObject> units = new List<GameObject>();
    private Transform unitRoot;
    private Coroutine wave;

    public HexEnemyRoute Route => route;
    public GameObject UnitPrefab => unitPrefab;
    public bool IsSpawning => wave != null;
    public int ActiveUnitCount { get { units.RemoveAll(unit => unit == null); return units.Count; } }

    private void Start()
    {
        if (spawnOnPlay) SpawnWave();
    }

    public void SpawnWave()
    {
        if (!Application.isPlaying || wave != null || !TryGetWaypoints(out List<Vector3> waypoints)) return;
        wave = StartCoroutine(SpawnWaveRoutine(waypoints));
    }

    public void SpawnOne()
    {
        if (Application.isPlaying && TryGetWaypoints(out List<Vector3> waypoints)) SpawnUnit(waypoints);
    }

    public void ClearUnits()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        wave = null;
        foreach (GameObject unit in units) if (unit != null) Destroy(unit);
        units.Clear();
        if (unitRoot != null) { Destroy(unitRoot.gameObject); unitRoot = null; }
    }

    private bool TryGetWaypoints(out List<Vector3> waypoints)
    {
        waypoints = null;
        if (route == null || unitPrefab == null)
        {
            Debug.LogWarning("Assign a Hex Enemy Route and Unit Prefab.", this);
            return false;
        }
        waypoints = route.GetWaypoints();
        if (waypoints != null && waypoints.Count >= 2) return true;
        Debug.LogWarning("The assigned route needs two connected walkable tiles.", this);
        return false;
    }

    private IEnumerator SpawnWaveRoutine(List<Vector3> waypoints)
    {
        for (int index = 0; index < unitCount; index++)
        {
            SpawnUnit(waypoints);
            if (index + 1 < unitCount) yield return new WaitForSeconds(spawnInterval);
        }
        wave = null;
    }

    private void SpawnUnit(List<Vector3> waypoints)
    {
        if (unitRoot == null)
        {
            unitRoot = new GameObject("Test Lane Units").transform;
            unitRoot.SetParent(transform, false);
        }
        var unit = Instantiate(unitPrefab, waypoints[0], Quaternion.identity, unitRoot);
        unit.name = unitPrefab.name + " (Test Lane)";
        float offset = MonsterVisualPreparation.Prepare(unit, null, unitHeight);
        if (!unit.TryGetComponent<EnemyHealth>(out var health)) health=unit.AddComponent<EnemyHealth>();
        var catalog=Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(catalog!=null)
        {
            foreach(var entry in catalog.Entries)
                if(entry!=null&&entry.Prefab==unitPrefab){var stats=entry.CreateDefinition().stats;health.SetDefenses(stats.physicalArmor,stats.magicResistance,stats.healsFromSporeborn);health.SetHealingAura(stats.auraHealAmount,stats.auraHealRadius);health.SetDeathStun(stats.deathStunRadius);health.SetSporeShield(stats.sporeShieldAmount,stats.sporeShieldRadius);health.SetPackWolf(stats.packWolf);health.SetSpeedAura(stats.speedAuraBonus,stats.speedAuraRadius);health.SetProjectileShield(stats.projectileShieldRadius);break;}
        }
        Animator animator = unit.GetComponentInChildren<Animator>();
        bool animated = animator != null && animator.runtimeAnimatorController != null;
        if (animated) { animator.applyRootMotion = false; animator.speed = animationSpeed; }
        units.Add(unit);
        StartCoroutine(Walk(unit, waypoints, offset, !animated));
    }

    private IEnumerator Walk(GameObject unit, List<Vector3> waypoints, float groundOffset, bool bob)
    {
        Vector3 position = waypoints[0];
        int next = 1;
        float distanceWalked = 0f;
        var health=unit.GetComponent<EnemyHealth>();var animator=unit.GetComponentInChildren<Animator>();
        Face(unit.transform, waypoints[next] - position, true);
        while (unit != null && next < waypoints.Count)
        {
            float packSpeed=health!=null?health.MovementSpeedMultiplier:1;
            float remaining = moveSpeed * packSpeed * Time.deltaTime;
            if(animator!=null&&animator.runtimeAnimatorController!=null)animator.speed=animationSpeed*packSpeed;
            while (remaining > 0f && next < waypoints.Count)
            {
                float distance = Vector3.Distance(position, waypoints[next]);
                if (distance <= .0001f) { position = waypoints[next++]; continue; }
                float step = Mathf.Min(remaining, distance);
                position = Vector3.MoveTowards(position, waypoints[next], step);
                remaining -= step;
                distanceWalked += step;
                if (step >= distance - .0001f) next++;
            }
            if (next < waypoints.Count) Face(unit.transform, waypoints[next] - position, false);
            float bounce = bob ? Mathf.Abs(Mathf.Sin(distanceWalked * 9f)) * .04f : 0f;
            unit.transform.position = position + Vector3.up * (groundOffset + bounce);
            yield return null;
        }
        units.Remove(unit);
        if (unit != null) Destroy(unit);
    }

    private static void Face(Transform unit, Vector3 direction, bool instant)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < .0001f) return;
        Quaternion target = Quaternion.LookRotation(direction);
        unit.rotation = instant ? target : Quaternion.RotateTowards(unit.rotation, target, 360f * Time.deltaTime);
    }

    private void OnDisable()
    {
        if (Application.isPlaying) ClearUnits();
    }
}
