using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Spawns test waves along a HexEnemyRoute.</summary>
[DisallowMultipleComponent]
public sealed class TestLaneUnitSpawner : MonoBehaviour
{
    [Header("Lane")]
    [SerializeField] private HexEnemyRoute route;
    [SerializeField] private GameObject unitPrefab;

    [Header("Wave")]
    [SerializeField] private bool loopingGuardianWave;
    [SerializeField] private bool oneOfEachFactionUnit;
    [SerializeField, Min(1)] private int unitCount = 10;
    [SerializeField, Min(0.01f)] private float spawnInterval = 0.5f;
    [SerializeField, Min(0.01f)] private float moveSpeed = 1f;
    [SerializeField, Min(0.1f)] private float unitHeight = 0.85f;
    [SerializeField, Min(0.1f)] private float animationSpeed = 1f;
    [SerializeField] private bool spawnOnPlay;

    private readonly List<GameObject> units = new List<GameObject>();
    private Transform unitRoot;
    private Coroutine wave;
    private PortalVisualEffects portals;
    private BoardVisual road;
    private readonly List<Material> portalMaterials = new List<Material>();
    private readonly Dictionary<Material, Material> repairedSkins = new Dictionary<Material, Material>();

    public HexEnemyRoute Route => route;
    public GameObject UnitPrefab => unitPrefab;
    public bool IsSpawning => wave != null;
    public int ActiveUnitCount { get { units.RemoveAll(unit => unit == null); return units.Count; } }

    private IEnumerator Start()
    {
        // Resolve the path after the orchestrator and tile meshes have initialized.
        yield return null;
        if (route != null && route.SpawnTile != null && route.GoalTile != null &&
            route.SpawnTile.GetComponentInParent<HexMap>() is HexMap map &&
            route.GetWaypoints() is List<Vector3> path && path.Count >= 2)
        {
            PlacePortal(map, "Incoming portal", path[0], path[1]);
            PlacePortal(map, "Outgoing portal", path[path.Count-1], path[path.Count-2]);
            PortalModelVisual.Install(map, portalMaterials);
            portals = new PortalVisualEffects(map);
            road = new BoardVisual(map);
            road.ApplyRoadPreview(route.FindPath().ConvertAll(tile => tile.GridPosition).ToArray(),
                Resources.Load<Material>("HexTile/HexRoad"));
        }
        if (spawnOnPlay) SpawnWave();
    }

    private static void PlacePortal(HexMap map, string label, Vector3 center, Vector3 facing)
    {
        var anchor = new GameObject(label).transform;
        anchor.SetParent(map.transform, false);
        anchor.SetPositionAndRotation(center, Quaternion.LookRotation(facing - center));
    }

    private void Update() => portals?.Tick();

    private void OnDestroy()
    {
        portals?.Dispose();
        road?.DisposeMazeTerrain();
        foreach (var material in portalMaterials) Destroy(material);
        foreach (var material in repairedSkins.Values) Destroy(material);
    }

    public void SpawnWave()
    {
        if (!Application.isPlaying || wave != null || !TryGetWaypoints(out List<Vector3> waypoints)) return;
        wave = StartCoroutine(SpawnWaveRoutine(waypoints));
    }

    public void SpawnOne()
    {
        if (Application.isPlaying && TryGetWaypoints(out List<Vector3> waypoints)) SpawnUnit(waypoints,unitPrefab);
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
        if (loopingGuardianWave || oneOfEachFactionUnit)
        {
            var catalog = Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog");
            var roster = new List<GameObject>();
            GameObject guardian = null;
            foreach (var entry in catalog.Entries)
            {
                if (entry == null || entry.Prefab == null || entry.CreateDefinition().shopTrait < 0) continue;
                if (loopingGuardianWave && entry.Id == "runekeeper_guardian") guardian = entry.Prefab;
                else roster.Add(entry.Prefab);
            }
            if (roster.Count == 0 || (loopingGuardianWave && guardian == null))
            {
                Debug.LogWarning("Missing faction units or Guardian in the test wave catalog.", this);
                yield break;
            }
            var spacing = new WaitForSeconds(spawnInterval);
            int count = loopingGuardianWave ? unitCount : roster.Count;
            int next = 0;
            do
            {
                for (int i = 1; i <= count; i++)
                {
                    bool shield = loopingGuardianWave && i % 3 == 0;
                    SpawnUnit(waypoints, shield ? guardian : roster[next++ % roster.Count]);
                    if (i < count) yield return spacing;
                }
                if (loopingGuardianWave) yield return new WaitForSeconds(5f);
            } while (loopingGuardianWave);
        }
        else for (int index = 0; index < unitCount; index++)
        {
            SpawnUnit(waypoints,unitPrefab);
            if (index + 1 < unitCount) yield return new WaitForSeconds(spawnInterval);
        }
        wave = null;
    }

    private static bool NeedsRepair(Material skin)
    {
        if (skin == null || skin.shader == null || !skin.shader.isSupported ||
            skin.shader.name == "Hidden/InternalErrorShader") return true;
        return skin.shader.name == "Standard" || skin.shader.name.StartsWith("Legacy Shaders/");
    }

    private void RestoreSkins(GameObject unit, GameObject prefab)
    {
#if UNITY_EDITOR
        GameObject model = null;
#endif
        foreach (var renderer in unit.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            if (!System.Array.Exists(slots, NeedsRepair)) continue;
#if UNITY_EDITOR
            // These multipart monsters use the original FBX's submesh order.
            if (model == null)
            {
                string path = UnityEditor.AssetDatabase.GetAssetPath(prefab);
                model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(System.IO.Path.ChangeExtension(path, ".fbx"));
            }
            var original = model != null ? model.transform.Find(renderer.name) : null;
            if (original != null && original.TryGetComponent(out MeshRenderer source))
            {
                var imported = source.sharedMaterials;
                for (int i=0; i<slots.Length && i<imported.Length; i++)
                    if (NeedsRepair(slots[i]) && imported[i] != null) slots[i] = imported[i];
            }
#endif
            for (int i=0; i<slots.Length; i++)
            {
                var skin = slots[i];
                if (!NeedsRepair(skin)) continue;
                var template = Resources.Load<Material>("GameplayUnlit");
                if (skin == null) { slots[i] = template; continue; }
                if (!repairedSkins.TryGetValue(skin, out var replacement))
                {
                    replacement = new Material(template);
                    replacement.color = skin.HasProperty("_BaseColor") ? skin.GetColor("_BaseColor") :
                        skin.HasProperty("_Color") ? skin.GetColor("_Color") : Color.gray;
                    if (skin.HasProperty("_MainTex") && skin.GetTexture("_MainTex") != null)
                        replacement.mainTexture = skin.GetTexture("_MainTex");
                    repairedSkins.Add(skin, replacement);
                }
                slots[i] = replacement;
            }
            renderer.sharedMaterials = slots;
        }
    }

    private void SpawnUnit(List<Vector3> waypoints, GameObject prefab)
    {
        if (unitRoot == null)
        {
            unitRoot = new GameObject("Test Lane Units").transform;
            unitRoot.SetParent(transform, false);
        }
        var unit = Instantiate(prefab, waypoints[0], Quaternion.identity, unitRoot);
        unit.name = prefab.name + " (Test Lane)";
        RestoreSkins(unit, prefab);
        portals?.Arrival(waypoints[0]);
        float speed = moveSpeed, cadence = animationSpeed;
        float offset = MonsterVisualPreparation.Prepare(unit, null, unitHeight);
        if (!unit.TryGetComponent<EnemyHealth>(out var health)) health=unit.AddComponent<EnemyHealth>();
        var catalog=Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(catalog!=null)
        {
            foreach(var entry in catalog.Entries)
                if(entry!=null&&entry.Prefab==prefab)
                {
                    if(entry.Id=="scrapling_runner")MonsterVisualPreparation.AddRunnerTrails(unit.transform,unitHeight);
                    var definition=entry.CreateDefinition();
                    var stats=definition.stats;
                    if(definition.shopTrait>=0)
                    {
                        var look=entry.CreatePresentation();
                        // Keep the lane's speed setting as a multiplier relative to a soldier.
                        speed=moveSpeed*stats.speed/.9f;
                        cadence=animationSpeed*look.animationSpeed*speed/look.animationReferenceSpeed;
                    }
                    health.SetDefenses(stats.physicalArmor,stats.magicResistance,stats.healsFromSporeborn);
                    health.SetHealingAura(stats.auraHealAmount,stats.auraHealRadius);
                    health.SetDeathStun(stats.deathStunRadius);
                    health.SetSporeShield(stats.sporeShieldAmount,stats.sporeShieldRadius);
                    health.SetPackWolf(stats.packWolf);
                    health.SetSpeedAura(stats.speedAuraBonus,stats.speedAuraRadius);
                    health.SetProjectileShield(stats.projectileShieldRadius);
                    break;
                }
        }
        Animator animator = unit.GetComponentInChildren<Animator>();
        bool animated = animator != null && animator.runtimeAnimatorController != null;
        if (animated) { animator.applyRootMotion = false; animator.speed = cadence; }
        units.Add(unit);
        StartCoroutine(Walk(unit, waypoints, offset, !animated, speed, cadence));
    }

    private IEnumerator Walk(GameObject unit, List<Vector3> waypoints, float groundOffset, bool bob, float speed, float cadence)
    {
        Vector3 position = waypoints[0];
        int next = 1;
        float distanceWalked = 0f;
        var health=unit.GetComponent<EnemyHealth>();var animator=unit.GetComponentInChildren<Animator>();
        Face(unit.transform, waypoints[next] - position, true);
        Quaternion heading = unit.transform.rotation;
        while (unit != null && next < waypoints.Count)
        {
            float packSpeed=health!=null?health.MovementSpeedMultiplier:1;
            float remaining = speed * packSpeed * Time.deltaTime;
            if(animator!=null&&animator.runtimeAnimatorController!=null)animator.speed=cadence*packSpeed;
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
            // Keep the visual kick out of the next frame's path steering.
            unit.transform.rotation = heading;
            if (next < waypoints.Count) Face(unit.transform, waypoints[next] - position, false);
            heading = unit.transform.rotation;
            if (health != null) unit.transform.rotation = health.ImpactTilt * heading;
            float bounce = bob ? Mathf.Abs(Mathf.Sin(distanceWalked * 9f)) * .04f : 0f;
            unit.transform.position = position + Vector3.up * (groundOffset + bounce);
            yield return null;
        }
        units.Remove(unit);
        if (unit != null)
        {
            if (next == waypoints.Count && health != null && health.IsAlive) portals?.Departure(position);
            Destroy(unit);
        }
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
