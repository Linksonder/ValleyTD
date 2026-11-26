#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Monsters;
using ValleyTD.Towers;

public sealed class TestBoardRunner : MonoBehaviour
{
    const string CurrentBoardSceneGuid = "da0f8308cd0e7464294f4e53819f6746";
    const string LegacyBoardSceneGuid = "913ecd47baa7a0c418c5b4a29c06e8b0";
    [SerializeField, Tooltip("Pick a run JSON asset. Leave empty to use PlaytestData/test-run.json.")]
    TextAsset runJson;
    const float Tick = .1f;
    static readonly int[] Speeds = {1, 2, 4, 8};
    static readonly string[] SpeedLabels = {"1×", "2×", "4×", "8×"};

    [Serializable] sealed class TowerResult
    {
        public int x, y, shots, kills;
        public string towerId;
        public long damage;
    }

    [Serializable] sealed class Report
    {
        public string notes, savedAtUtc;
        public int waveNumber, towerCount;
        public string result;
        public int scheduled, spawned, kills, leaks, stillActive, ticks;
        public float simulatedSeconds;
        public long totalDamage;
        public TestRunScenario scenario;
        public WaveSpawn[] plan;
        public TowerResult[] leaderboard;
    }

    BoardDefinition original;
    MatchRules rules;
    MonsterCatalog catalog;
    BoardSimulation board;
    BoardVisual visual;
    Camera boardCamera;
    TestRunScenario scenario;
    WaveSpawn[] wave;
    Dictionary<int, TowerResult> towerResults;
    Func<int, string> towerTooltip;
    Dictionary<string, TestRunScenario.Monster> monsterOverrides;
    int tickNumber, nextSpawn, sequence, leaks, speedIndex, visualRun, lastRenderedTick;
    float accumulated;
    bool running, paused;
    string finishReason, status = "";
    string reportNotes = "";
    string boardPath;
    string runtimeJsonPath;
    string scenarioFileName;
    Vector2 scroll;
    GUIStyle leaderboardRowStyle;
    static string ProjectPath => Directory.GetParent(Application.dataPath).FullName;
    static string DataFolder => Path.Combine(ProjectPath, "PlaytestData");
    static string DefaultInputPath => Path.Combine(DataFolder, "test-run.json");
    public string SetupLabel => runtimeJsonPath ??
        (runJson != null ? AssetDatabase.GetAssetPath(runJson) : "PlaytestData/test-run.json");

    public TestRunScenario ReadSetup()
    {
        if (runtimeJsonPath != null) return ParseSetup(File.ReadAllText(runtimeJsonPath));
        string path = Path.Combine(ProjectPath, SetupLabel);
        if (runJson == null && !File.Exists(path)) return null;
        return ParseSetup(File.Exists(path) ? File.ReadAllText(path) : runJson.text);
    }

    static TestRunScenario ParseSetup(string json) =>
        JsonUtility.FromJson<TestRunScenario>(json) ?? throw new ArgumentException("Expected a run JSON object.");

    void Start()
    {
        try { BeginLoadBoard(MapPath(ReadSetup()?.map ?? TestRunScenario.MapId)); }
        catch (Exception error) { status = error.Message; Debug.LogException(error); }
    }

    static string MapPath(string map)
    {
        if (!TestRunScenario.IsSupportedMap(map)) throw new ArgumentException("Unknown scenario map: " + map);
        string path = AssetDatabase.GUIDToAssetPath(map == TestRunScenario.MapId ? CurrentBoardSceneGuid : LegacyBoardSceneGuid);
        if (string.IsNullOrEmpty(path)) throw new FileNotFoundException("The scenario's map scene could not be found: " + map);
        return path;
    }

    void BeginLoadBoard(string path)
    {
        boardPath = path;
        if (string.IsNullOrEmpty(boardPath))
        {
            status = "The scenario's board scene could not be found.";
            return;
        }
        Scene existing = SceneManager.GetSceneByPath(boardPath);
        if (existing.IsValid() && existing.isLoaded)
        {
            OnBoardLoaded(existing, LoadSceneMode.Additive);
            return;
        }
        status = "Loading " + Path.GetFileNameWithoutExtension(boardPath) + "…";
        SceneManager.sceneLoaded += OnBoardLoaded;
        try
        {
            EditorSceneManager.LoadSceneAsyncInPlayMode(boardPath, new LoadSceneParameters(LoadSceneMode.Additive));
        }
        catch (Exception error)
        {
            SceneManager.sceneLoaded -= OnBoardLoaded;
            status = error.Message;
            Debug.LogException(error);
        }
    }

    IEnumerator SwitchBoard(string path)
    {
        running = paused = false;
        visual?.Dispose(); visual = null; board = null; original = null;
        status = "Switching scenario map…";
        var previous = SceneManager.GetSceneByPath(boardPath);
        SceneManager.SetActiveScene(gameObject.scene);
        if (previous.IsValid() && previous.isLoaded) yield return SceneManager.UnloadSceneAsync(previous);
        BeginLoadBoard(path);
    }

    void OnBoardLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != boardPath) return;
        SceneManager.sceneLoaded -= OnBoardLoaded;
        SceneManager.SetActiveScene(scene);
        Initialize(scene);
    }

    void Initialize(Scene scene)
    {
        try
        {
            var roots = scene.GetRootGameObjects();
            var maps = roots.SelectMany(root => root.GetComponentsInChildren<HexMap>()).ToArray();
            var detail = roots.SelectMany(root => root.GetComponentsInChildren<V2DetailScene>()).FirstOrDefault();
            var neighbours = detail != null ? detail.neighbours ?? Array.Empty<HexMap>() : Array.Empty<HexMap>();
            var map = maps.Where(candidate => !neighbours.Contains(candidate) && candidate.GetComponent<HexEnemyRoute>() != null)
                .OrderByDescending(candidate => candidate.GetComponent<HexEnemyRoute>().enabled).First();
            var route = map.GetComponent<HexEnemyRoute>();
            // The wave tester simulates one board, not the two multiplayer display copies.
            foreach (var other in maps.Where(candidate => candidate != map)) other.gameObject.SetActive(false);
            var shop = roots.SelectMany(root => root.GetComponentsInChildren<TowerShop>()).First();
            boardCamera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>()).First(camera => camera.CompareTag("MainCamera"));
            original = SceneBoardDefinition.Read(map, route);
            route.enabled = false;
            shop.enabled = false;
            foreach (var root in roots)
            {
                foreach (var tower in root.GetComponentsInChildren<ArrowTower>()) tower.enabled = false;
                foreach (var tower in root.GetComponentsInChildren<RunekeeperLaserTower>()) tower.enabled = false;
            }

            var pan = boardCamera.GetComponent<MapCameraController>();
            if (pan == null) pan = boardCamera.gameObject.AddComponent<MapCameraController>();
            pan.SetMap(map);
            pan.EnableMatchControls();

            rules = new MatchRules
            {
                tickSeconds = Tick, startingLives = 1000000,
                waves = WaveSettingsAsset.LoadSettings(),
                towerProgression = TowerProgressionAsset.Load().CreateSettings()
            };
            var asset = Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
            catalog = asset.CreateRuntimeCatalog();
            visual = new BoardVisual(map, shop.ArrowTowerPrefab, scene);
            if (runJson == null && !File.Exists(DefaultInputPath))
            {
                Directory.CreateDirectory(DataFolder);
                WriteTemplate();
            }
            LoadSetup();
        }
        catch (Exception error) { status = error.Message; Debug.LogException(error); }
    }

    void WriteTemplate()
    {
        var template = new TestRunScenario();
        var existing = original.Cells.Where(cell => cell.tower && rules.towerProgression.Find(cell.towerKind) != null).ToArray();
        if (existing.Length == 0)
        {
            var spawn = original.Cells[original.Spawn].position;
            foreach (int index in Enumerable.Range(0, original.Cells.Length)
                .Where(i => i != original.Spawn && i != original.Goal && !original.Cells[i].river)
                .OrderBy(i => Vector3.Distance(original.Cells[i].position, spawn)))
            {
                var cell = original.Cells[index];
                template.raisedHexes = new[] {new TestRunScenario.Hex {x = cell.x, y = cell.y, height = Mathf.Max(2f, cell.height)}};
                template.towers = new[] {new TestRunScenario.Tower {x = cell.x, y = cell.y, towerId = "justicar_watchtower"}};
                try
                {
                    new BoardSimulation(template.BuildBoard(original, rules.towerProgression), rules, template.seed, catalog);
                    break;
                }
                catch (ArgumentException)
                {
                    template.towers = Array.Empty<TestRunScenario.Tower>();
                    template.raisedHexes = Array.Empty<TestRunScenario.Hex>();
                }
            }
        }
        else
        {
            template.towers = existing.Select(cell => new TestRunScenario.Tower
            {
                x = cell.x, y = cell.y, towerId = rules.towerProgression.Find(cell.towerKind).id
            }).ToArray();
            template.raisedHexes = existing.Where(cell => cell.height <= 1.01f)
                .Select(cell => new TestRunScenario.Hex {x = cell.x, y = cell.y}).ToArray();
        }
        File.WriteAllText(DefaultInputPath, JsonUtility.ToJson(template, true));
    }

    void ChooseJson()
    {
        if (this == null || running || visual == null) return;
        string folder = Path.GetDirectoryName(Path.Combine(ProjectPath, SetupLabel));
        string path = EditorUtility.OpenFilePanel("Choose Run JSON", folder, "json");
        if (!string.IsNullOrEmpty(path)) LoadSetup(path);
    }

    void LoadSetup(string chosenPath = null)
    {
        try
        {
            string sourcePath = chosenPath ?? SetupLabel;
            var candidate = chosenPath != null ? ParseSetup(File.ReadAllText(chosenPath)) : ReadSetup();
            if (candidate == null) throw new FileNotFoundException("Run JSON could not be found.");
            string path = MapPath(candidate.map);
            if (path != boardPath)
            {
                if (chosenPath != null) runtimeJsonPath = chosenPath;
                StartCoroutine(SwitchBoard(path));
                return;
            }
            var plan = candidate.BuildWave(catalog, rules);
            Prepare(candidate, plan);
            scenarioFileName = Path.GetFileNameWithoutExtension(sourcePath);
            if (chosenPath != null) runtimeJsonPath = chosenPath;
            status = "Ready. Click Run Wave to start.";
        }
        catch (Exception error) { status = "Could not load JSON. " + error.Message; }
    }

    void Prepare(TestRunScenario setup, WaveSpawn[] plan)
    {
        var definition = setup.BuildBoard(original, rules.towerProgression);
        var overrides = setup.BuildMonsterOverrides(catalog);
        var next = new BoardSimulation(definition, rules, setup.seed, catalog) { CurrentRound = setup.waveNumber };
        var results = new Dictionary<int, TowerResult>();
        foreach (var tower in setup.towers ?? Array.Empty<TestRunScenario.Tower>())
        {
            int cell = definition.Index(tower.x, tower.y);
            results.Add(cell, new TowerResult {x = tower.x, y = tower.y, towerId = tower.towerId});
        }
        next.TowerAttacked += cell =>
        {
            if (results.TryGetValue(cell, out var row)) row.shots++;
        };
        next.TowerDamageApplied += (cell, damage, killed) =>
        {
            if (!results.TryGetValue(cell, out var row)) return;
            row.damage += damage;
            if (killed) row.kills++;
        };
        next.Observed += entry => { if (entry.kind == "leak") leaks += entry.count; };

        board = next;
        monsterOverrides = overrides;
        scenario = setup;
        wave = plan;
        towerResults = results;
        tickNumber = nextSpawn = leaks = 0;
        running = paused = false;
        finishReason = null;
        reportNotes = "";
        accumulated = 0f;
        lastRenderedTick = 0;
        // The visual board clears old creatures and shot IDs whenever its board key changes.
        visual.ApplyLive(board, ++visualRun, ++sequence, Tick);
    }

    void Run()
    {
        try
        {
            Prepare(scenario, wave);
            running = true;
            status = "Running.";
        }
        catch (Exception error) { status = error.Message; }
    }

    void AdvanceTick()
    {
        if (!running) return;
        float seconds = tickNumber * Tick;
        while (nextSpawn < wave.Length && wave[nextSpawn].at <= seconds + .0001f)
        {
            var spawn = wave[nextSpawn++];
            monsterOverrides.TryGetValue(spawn.monsterId, out var stats);
            board.Spawn(nextSpawn, -1, monsterId: spawn.monsterId, round: scenario.waveNumber,
                healthOverride: stats?.hp, speedOverride: stats?.speed);
        }
        board.EventTime = seconds + Tick;
        board.Tick(Tick);
        tickNumber++;
        if (nextSpawn == wave.Length && board.Minions.Count == 0 && board.PendingSpawns == 0)
            Finish("completed");
        else if (tickNumber * Tick >= scenario.maxSeconds)
            Finish("time_limit");
    }

    void Update()
    {
        if (board == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .2f) * Speeds[speedIndex];
        bool advancing = running && !paused;
        if (running && !paused)
        {
            accumulated += dt;
            while (running && accumulated >= Tick)
            {
                accumulated -= Tick;
                AdvanceTick();
            }
        }
        float manualStep = 0f;
        if (lastRenderedTick != tickNumber)
        {
            visual.ApplyLive(board, visualRun, ++sequence, Tick);
            manualStep = Tick;
            lastRenderedTick = tickNumber;
        }
        visual.Update(advancing ? dt : manualStep, boardCamera);
    }

    TowerResult[] Leaderboard() => towerResults.Values
        .OrderByDescending(row => row.damage).ThenByDescending(row => row.kills).ThenBy(row => row.x).ThenBy(row => row.y).ToArray();

    string TowerTooltip(int cell)
    {
        if (towerResults == null || !towerResults.TryGetValue(cell, out var row)) return null;
        string name = rules.towerProgression.Find(board.TowerKinds[cell])?.name ?? row.towerId;
        string damagePerShot = row.shots > 0 ? $"{(double)row.damage / row.shots:N1}" : "—";
        return $"{name}\nHex ({row.x}, {row.y})\nDamage dealt: {row.damage:N0}\nShots: {row.shots:N0}\nDamage per shot: {damagePerShot}\nKills: {row.kills:N0}";
    }

    void Finish(string reason)
    {
        running = paused = false;
        finishReason = reason;
        status = reason == "completed" ? "Wave complete." : "Time limit reached.";
    }

    void SaveReport()
    {
        try
        {
            var savedAt = DateTime.UtcNow;
            var report = new Report
            {
                notes = reportNotes.Trim(), savedAtUtc = savedAt.ToString("O"),
                waveNumber = scenario.waveNumber, towerCount = towerResults.Count,
                scenario = this.scenario, scheduled = wave.Length, spawned = nextSpawn, leaks = this.leaks,
                stillActive = board.Minions.Count + board.PendingSpawns, ticks = tickNumber, simulatedSeconds = tickNumber * Tick,
                result = finishReason, plan = wave, leaderboard = Leaderboard()
            };
            report.kills = report.leaderboard.Sum(row => row.kills);
            report.totalDamage = report.leaderboard.Sum(row => row.damage);
            string folder = Path.Combine(DataFolder, "Reports");
            Directory.CreateDirectory(folder);
            string reportPath = Path.Combine(folder, $"report-wave{scenario.waveNumber}-{scenarioFileName}-{savedAt:yyyyMMdd-HHmmss-fff}.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            status = "Report saved: " + Path.GetFileName(reportPath);
        }
        catch (Exception error) { status = "Report could not be saved. " + error.Message; }
    }

    void OnGUI()
    {
        const float margin = 12f;
        float width = Mathf.Min(415f, Screen.width * .4f);
        float height = Mathf.Min(490f, Mathf.Max(0f, Screen.height - 2f * margin));
        var panel = new Rect(Screen.width - width - margin, margin, width, height);
        visual?.DrawBars(boardCamera, towerTooltip ??= TowerTooltip, !panel.Contains(Event.current.mousePosition));
        GUILayout.BeginArea(panel, GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("Wave Test Runner", GUI.skin.label);
        GUILayout.Label(new GUIContent(Path.GetFileName(SetupLabel), SetupLabel));
        using (new EditorGUI.DisabledScope(running || visual == null))
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Choose JSON…")) EditorApplication.delayCall += ChooseJson;
            if (GUILayout.Button("Reload JSON")) LoadSetup();
            GUILayout.EndHorizontal();
        }
        if (scenario != null)
        {
            GUILayout.Label($"Wave {scenario.waveNumber}   •   Seed {scenario.seed}   •   {wave.Length} scheduled units");
            GUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(running || visual == null))
                if (GUILayout.Button(finishReason == null ? "Run Wave" : "Rerun Same Wave")) Run();
            using (new EditorGUI.DisabledScope(!running))
                if (GUILayout.Button(paused ? "Resume" : "Pause")) { paused = !paused; accumulated = 0f; }
            using (new EditorGUI.DisabledScope(!running || !paused))
                if (GUILayout.Button("Step Tick")) AdvanceTick();
            GUILayout.EndHorizontal();
            GUILayout.Label("Simulation Speed");
            speedIndex = GUILayout.Toolbar(speedIndex, SpeedLabels);
            var leaderboard = Leaderboard();
            GUILayout.Label($"Damage {leaderboard.Sum(row => row.damage):N0}   •   Kills {leaderboard.Sum(row => row.kills)}   •   Leaks {leaks}");
            GUILayout.Label($"{tickNumber * Tick:0.0}s simulated   •   {nextSpawn}/{wave.Length} dispatched");
            using (new EditorGUI.DisabledScope(finishReason == null))
            {
                GUILayout.Label("Run Notes");
                reportNotes = GUILayout.TextArea(reportNotes, GUILayout.Height(54f));
                if (GUILayout.Button("Save Report")) SaveReport();
            }
            if (finishReason != null)
            {
                GUILayout.Label(finishReason == "completed" ? "Damage Leaderboard" : "Time Limit Reached");
                leaderboardRowStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
                foreach (var row in leaderboard)
                    GUILayout.Label($"{row.towerId} ({row.x}, {row.y})   •   {row.damage:N0} damage, {row.shots:N0} shots, {row.kills} kills", leaderboardRowStyle);
            }
        }
        GUILayout.Label(status);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        EditorApplication.delayCall -= ChooseJson;
        SceneManager.sceneLoaded -= OnBoardLoaded;
        visual?.Dispose();
    }
}
#endif
