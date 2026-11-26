#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;

[Serializable]
public sealed class TestRunScenario
{
    public const string MapId = "tower_defense_v2";
    public const string LegacyMapId = "tower_defense_map";
    public static bool IsSupportedMap(string id) => id == MapId || id == LegacyMapId;
    const int MaxSpawns = 4096;

    [Serializable] public sealed class Hex { public int x, y; public float height = 2f; }
    [Serializable] public sealed class Tower { public int x, y; public string towerId; }
    [Serializable] public sealed class Monster
    {
        public string monsterId;
        public int hp;
        public float speed;
    }
    [Serializable] public sealed class Group
    {
        public string monsterId;
        public int count = 1;
        public float startSeconds, intervalSeconds = .35f;
    }

    public int version = 1;
    public string map = MapId;
    public int waveNumber = 1, seed = 1347;
    public float maxSeconds = 120f;
    public Hex[] raisedHexes = Array.Empty<Hex>();
    public Tower[] towers = Array.Empty<Tower>();
    public Monster[] monsters = Array.Empty<Monster>();
    // An empty list uses the game's authored wave for waveNumber.
    public Group[] customWave = Array.Empty<Group>();

    public BoardDefinition BuildBoard(BoardDefinition original, TowerProgressionSettings progression)
    {
        if (version != 1 || !IsSupportedMap(map)) throw new ArgumentException("Unsupported run format or map ID.");
        if (waveNumber < 1 || waveNumber > 1000 || !Finite(maxSeconds) || maxSeconds < 1f || maxSeconds > 600f)
            throw new ArgumentException("Use a wave number from 1 to 1000 and a run limit from 1 to 600 seconds.");

        var cells = original.Cells.Select(cell => new BoardDefinition.Cell
        {
            x = cell.x, y = cell.y, position = cell.position,
            height = cell.height, river = cell.river, crossing = cell.crossing
        }).ToArray();
        var edited = new HashSet<int>();
        foreach (var hex in raisedHexes ?? Array.Empty<Hex>())
        {
            if (hex == null || !Finite(hex.height) || hex.height <= 1.01f || hex.height > 1000f)
                throw new ArgumentException("Each raised hex needs a finite height greater than 1.01.");
            int index = EditableCell(original, hex.x, hex.y);
            if (!edited.Add(index)) throw new ArgumentException($"Duplicate raised hex ({hex.x}, {hex.y}).");
            cells[index].height = hex.height;
        }
        foreach (var tower in towers ?? Array.Empty<Tower>())
        {
            if (tower == null) throw new ArgumentException("Missing tower entry.");
            int index = EditableCell(original, tower.x, tower.y);
            var cell = cells[index];
            var form = progression.forms.FirstOrDefault(candidate => candidate.id == tower.towerId);
            if (form == null) throw new ArgumentException($"Unknown tower ID: {tower.towerId}.");
            if (cell.tower || cell.height <= 1.01f)
                throw new ArgumentException($"Place just one tower on a raised hex ({tower.x}, {tower.y}).");
            cell.tower = true;
            cell.towerKind = form.kind;
        }

        var spawn = cells[original.Spawn];
        var goal = cells[original.Goal];
        var portals = original.Portals.Select(i => new Vector2Int(cells[i].x, cells[i].y)).ToArray();
        return new BoardDefinition(cells, new Vector2Int(spawn.x, spawn.y), new Vector2Int(goal.x, goal.y),
            portals.Length == 0 ? null : portals, original.FixedPortalRoute);
    }

    public WaveSpawn[] BuildWave(MonsterCatalog catalog, MatchRules rules)
    {
        if (customWave == null || customWave.Length == 0)
            return WavePlanner.Generate(catalog, rules.waves, seed, waveNumber, rules.combatSeconds).spawns;

        var spawns = new List<WaveSpawn>();
        foreach (var group in customWave)
        {
            if (group == null || string.IsNullOrEmpty(group.monsterId) || !catalog.TryGet(group.monsterId, out _))
                throw new ArgumentException("Every custom wave group needs a valid monster ID.");
            if (group.count < 1 || group.count > MaxSpawns - spawns.Count ||
                !Finite(group.startSeconds) || !Finite(group.intervalSeconds) || group.startSeconds < 0f ||
                group.intervalSeconds < 0f || group.startSeconds + (group.count - 1) * group.intervalSeconds >= maxSeconds)
                throw new ArgumentException("Invalid custom wave count or timing. All spawns must fit within the run limit.");
            for (int i = 0; i < group.count; i++)
                spawns.Add(new WaveSpawn {monsterId = group.monsterId, at = group.startSeconds + i * group.intervalSeconds});
        }
        return spawns.OrderBy(spawn => spawn.at).ToArray();
    }

    public Dictionary<string, Monster> BuildMonsterOverrides(MonsterCatalog catalog)
    {
        var overrides = new Dictionary<string, Monster>(StringComparer.Ordinal);
        foreach (var monster in monsters ?? Array.Empty<Monster>())
        {
            if (monster == null || !catalog.TryGet(monster.monsterId, out _))
                throw new ArgumentException($"Unknown monster ID in monsters: {monster?.monsterId ?? "(missing)"}.");
            if (monster.hp < 1 || !Finite(monster.speed) || monster.speed <= 0f)
                throw new ArgumentException($"Monster '{monster.monsterId}' needs positive hp and speed.");
            if (!overrides.TryAdd(monster.monsterId, monster))
                throw new ArgumentException($"Duplicate monster override: {monster.monsterId}.");
        }
        return overrides;
    }

    static int EditableCell(BoardDefinition board, int x, int y)
    {
        int index = board.Index(x, y);
        if (index < 0 || index == board.Spawn || index == board.Goal || board.Cells[index].river ||
            !board.FixedPortalRoute && board.Portals.Contains(index))
            throw new ArgumentException($"Hex ({x}, {y}) is outside the board, in a river, or on the spawn or goal.");
        return index;
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
#endif
