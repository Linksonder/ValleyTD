using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using ValleyTD.Match;
using ValleyTD.Monsters;
using ValleyTD.ProjectileLab;
using ValleyTD.Towers;

/// <summary>Presentation only: no health components, target selection or gameplay coroutines.</summary>
public sealed partial class BoardVisual : IDisposable
{
    private sealed class Actor { public string monsterId;public MonsterPresentation presentation;public GameObject root;public Transform body,projectileAnchor;public HealingAuraVisual healingVisual;public int healPulse;public GuardianBubbleVisual guardianVisual;public Transform shieldVisual;public int shield;public LineRenderer runeMark,corruptionMark,slowMark;public bool slowed;public int runeCount,corruptionCount;public float runeMarkPulse=1;public Vector3 bodyBase;public float speed,height;public Vector3 start,target;public Quaternion startRotation,rotation;public int hp,maxHp;public Animator animator;public Renderer[] renderers;public ShadowCastingMode[] shadows; }
    private readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
    private readonly Dictionary<string,Stack<Actor>> pools=new Dictionary<string,Stack<Actor>>(StringComparer.Ordinal);
    private readonly Stack<ModularTower>[] towerPools=Enumerable.Range(0,TowerStats.KindCount).Select(_=>new Stack<ModularTower>()).ToArray();
    private readonly ModularTower wildfangPrefab,runekeeperPrefab,cannonPrefab,ballistaPrefab;
    private readonly ModularTower[] progressionPrefabs=new ModularTower[TowerStats.KindCount];
    private readonly TowerProgressionSettings progression;
    private readonly TowerBlessingVisual sanctuaryBlessings;
    private readonly SunspireHexEffect sunspireHexEffect;
    private BoardSnapshot towerFrame;
    public bool ShowTowerLabels=true; private readonly bool terrainAndTowersOnly;
    private GUIStyle towerLabelStyle;
    private Material slowMarkerMaterial;
    private sealed class Flight { public Transform root;public Vector3 from,to,contactPoint;public Quaternion contactRotation;public float age,duration;public int targetId;public TowerKind kind;public TowerAttack attack;public bool landed; }
    private readonly List<Flight> flights=new List<Flight>();
    private readonly Stack<Flight> arrowPool=new Stack<Flight>();
    private readonly Mesh arrowMesh,cannonMesh,sawMesh;
    private sealed class Impact { public LineRenderer line,echo;public Transform flash;public float age;public Vector3 center;public float radius,duration;public bool runePulse; }
    private readonly List<Impact> impacts=new List<Impact>();
    private readonly Stack<Impact> impactPool=new Stack<Impact>();
    private readonly Dictionary<int,int> seenShots=new Dictionary<int,int>();
    private sealed class BeamView { public TowerLaserBeam visual;public int target;public Vector3 from,to;public ModularTower tower;public FloatingCrystal crystal;public bool starter;public float nextSound; }
    private readonly BeamView[] beamViews;
    private readonly TowerWeaponView[] weaponViews;
    private readonly int[] weaponTargets;
    private readonly SporebornEffects[] sporeViews;
    private readonly Transform actorRoot;
    private readonly List<int> projectileCells = new List<int>();
    private Transform projectileRoot;
    private const int MaxProjectileEffects = 48;
    private readonly HexTile[] tiles;
    private readonly ModularTower towerPrefab;
    private readonly Dictionary<string,GameObject> creaturePrefabs=new Dictionary<string,GameObject>(StringComparer.Ordinal);
    private readonly Dictionary<string,MonsterPresentation> creatureLooks=new Dictionary<string,MonsterPresentation>(StringComparer.Ordinal);
    private readonly HexMonsterPool monsters;
    private readonly Material arrowMaterial,cannonMaterial,runeMaterial,runeWaveMaterial,fangMaterial,sporeMaterial;
    private readonly Material blobMaterial;
    private readonly Mesh blobMesh;
    private readonly Matrix4x4[] blobMatrices=new Matrix4x4[1023];
    private readonly RiverCrossingStyle river;
    private int lastSequence;
    private int lastBoard = -1;
    private float blendTime,blendDuration=.2f;
    private readonly HashSet<int> alive=new HashSet<int>();
    private readonly List<int> removed=new List<int>();
    private readonly BoardSnapshot liveFrame=new BoardSnapshot();
    private PortalVisualEffects portalEffects;
    private readonly System.Collections.Generic.List<Material> portalFrameMaterials=new System.Collections.Generic.List<Material>();
    private float nextDetailUpdate;
    public int ActorCount=>actors.Count;
    public string[] VisibleMonsterTypes=>actors.Values.Select(a=>a.monsterId).Distinct().OrderBy(id=>id,StringComparer.Ordinal).ToArray();
    private void Release(Actor actor)
    {
        if(actor.projectileAnchor!=null){actor.projectileAnchor.gameObject.SetActive(false);UnityEngine.Object.Destroy(actor.projectileAnchor.gameObject);actor.projectileAnchor=null;}
        actor.root.SetActive(false);
        if(!pools.TryGetValue(actor.monsterId,out var pool)){pool=new Stack<Actor>();pools.Add(actor.monsterId,pool);}
        pool.Push(actor);
    }
    public void ApplyLive(BoardSimulation board,int player,int sequence,float interval)
    {
        if(lastBoard==player&&lastSequence==sequence)return;
        if(lastBoard!=player||liveFrame.routeRevision!=board.RouteRevision||liveFrame.enemyRoute==null)liveFrame.enemyRoute=board.PreferredHordePath.ToArray();
        liveFrame.routeRevision=board.RouteRevision;
        liveFrame.runeCharges=board.RuneCharges;liveFrame.runePulses=board.RunePulses;
        liveFrame.mazeSettings=board.MazeRules;liveFrame.empoweredHexes=board.EmpoweredHexes.Select(e=>(int)e).ToArray();
        liveFrame.killFeedback=board.RecentKills.ToArray();
        liveFrame.illuminatedHexes=board.IlluminatedHexes.ToArray();
        liveFrame.upgradeStates=board.UpgradeStates;liveFrame.upgradeSelection=board.UpgradeSelection;liveFrame.upgradeRevision=board.UpgradeRevision;
        liveFrame.towerDamageBonus=board.TowerDamageBonus;liveFrame.towerSpeedBonus=board.TowerSpeedBonus;liveFrame.traitShards=board.TraitShards;liveFrame.towerLevels=board.TowerLevels;liveFrame.towerShards=board.TowerShards;liveFrame.blessings=board.Blessings;
        liveFrame.traitAffinities=board.TraitAffinities;liveFrame.unlockedAffinities=board.UnlockedAffinities;
        liveFrame.board=player;liveFrame.sequence=sequence;liveFrame.heights=board.Heights;liveFrame.towers=board.Towers;
        if(liveFrame.towerKinds==null)liveFrame.towerKinds=new int[board.TowerKinds.Length];
        for(int i=0;i<board.TowerKinds.Length;i++)liveFrame.towerKinds[i]=(int)board.TowerKinds[i];
        liveFrame.riverStyle=river!=null?(int)river.Style:0;
        Apply(liveFrame,interval,board);
    }
    public HexMap Map { get; }
    public bool IsVisible { get; private set; }=true;
    public void Invalidate(){lastSequence=-1;lastBoard=-1;}
    public void SetActorsVisible(bool visible)
    {
        portalEffects?.SetVisible(visible&&IsVisible);
        if(actorRoot.gameObject.activeSelf!=visible)actorRoot.gameObject.SetActive(visible);
        foreach(var effect in deathEffects)if(effect.root.gameObject.activeSelf!=visible)effect.root.gameObject.SetActive(visible);
    }
    public void SetVisible(bool visible)
    {
        if(visible==IsVisible)return;
        if(visible)lastSequence=-1;
        IsVisible=visible;if(roadRoot!=null)roadRoot.SetActive(visible);actorRoot.gameObject.SetActive(visible);
        foreach(var effect in deathEffects)effect.root.gameObject.SetActive(visible);
        if(empowermentMarks!=null)for(int i=0;i<empowermentMarks.Length;i++)
            if(empowermentMarks[i]!=null)empowermentMarks[i].gameObject.SetActive(visible&&towerFrame?.empoweredHexes!=null&&i<towerFrame.empoweredHexes.Length&&towerFrame.empoweredHexes[i]!=0);
    }
    // Terrain-only journal preview reuses the game road without loading towers, units or combat visuals.
    public BoardVisual(HexMap map)
    {
        Map=map;tiles=map.GetComponentsInChildren<HexTile>(true).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
    }
    public void ApplyMazeTerrain(MazeDraft draft,int revision)
    {
        var heights=Enumerable.Range(0,tiles.Length).Select(draft.HeightAt).ToArray();
        for(int cell=0;cell<tiles.Length;cell++)tiles[cell].ApplyViewHeight(heights[cell]);
        UpdateRoad(new BoardSnapshot{board=0,routeRevision=revision,heights=heights,enemyRoute=draft.Path});
    }
    public void DisposeMazeTerrain()=>DisposeRoad();
    public void ApplyRoadPreview(Vector2Int[] route,Material surface=null)
    {
        var indices=tiles.Select((tile,index)=>(tile.GridPosition,index)).ToDictionary(pair=>pair.GridPosition,pair=>pair.index);
        if(route==null||route.Any(cell=>!indices.ContainsKey(cell)))return;
        roadVergeWidth=surface!=null?.11f:.12f;
        UpdateRoad(new BoardSnapshot{board=0,routeRevision=++previewRoadRevision,
            heights=tiles.Select(tile=>tile.SurfaceHeight).ToArray(),enemyRoute=route.Select(cell=>indices[cell]).ToArray()});
        ApplyRoadSurface(surface);
        if(roadRoot!=null)roadRoot.hideFlags=HideFlags.DontSave;
    }
    public void RefreshRoadMaterial(Material surface) => ApplyRoadSurface(surface);
    private void ApplyRoadSurface(Material surface)
    {
        if(surface!=null&&roadMaterials!=null)
        {
            roadMaterials[0].CopyPropertiesFromMaterial(surface);
            var sand=surface.GetColor("_BaseColor");
            roadMaterials[1].SetColor("_BaseColor",sand*.74f);
            roadMaterials[1].SetColor("_LightColor",sand*.83f);
            roadMaterials[1].SetFloat("_PatternScale",surface.GetFloat("_PatternScale"));
            roadMaterials[2].SetColor("_BaseColor",surface.GetColor("_LightColor"));
        }
    }
    private int previewRoadRevision;
    public BoardVisual(HexMap map,ModularTower prefab,Scene scene,bool terrainAndTowersOnly=false)
    {
        PortalModelVisual.Install(map,portalFrameMaterials);
        this.terrainAndTowersOnly=terrainAndTowersOnly;ShowTowerLabels=!terrainAndTowersOnly;Map=map;towerPrefab=prefab;tiles=map.GetComponentsInChildren<HexTile>(true).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        beamViews=new BeamView[tiles.Length];weaponViews=new TowerWeaponView[tiles.Length];weaponTargets=new int[tiles.Length];sporeViews=new SporebornEffects[tiles.Length];
        wildfangPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Roster/Wildfang")?.GetComponent<ModularTower>();runekeeperPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Roster/Runekeeper")?.GetComponent<ModularTower>();
        cannonPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Scraplings/Boomcannon")?.GetComponent<ModularTower>();ballistaPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Wildfang/FangBallista")?.GetComponent<ModularTower>();
        progression=TowerProgressionAsset.Load().CreateSettings();foreach(var form in progression.forms)progressionPrefabs[(int)form.kind]=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab(form.prefabResource)?.GetComponent<ModularTower>();
        river=map.GetComponentInChildren<RiverCrossingStyle>(true)??scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>(true)).FirstOrDefault();
        var root=new GameObject("Board Visual Actors");SceneManager.MoveGameObjectToScene(root,scene);actorRoot=root.transform;
        sanctuaryBlessings=new TowerBlessingVisual(tiles,progression,actorRoot);
        sunspireHexEffect=new SunspireHexEffect();
        monsters=Resources.Load<HexMonsterPool>("HexMonsters");
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(catalog==null)throw new InvalidOperationException("Monster catalog is missing.");
        foreach(var entry in catalog.Entries){creaturePrefabs.Add(entry.Id,entry.Prefab);creatureLooks.Add(entry.Id,entry.CreatePresentation());}
        arrowMaterial=new Material(Resources.Load<Material>("GameplayUnlit"));arrowMaterial.color=new Color(1f,.73f,.28f);cannonMaterial=new Material(arrowMaterial){color=new Color(.2f,.23f,.26f)};runeMaterial=new Material(arrowMaterial){color=new Color(.2f,.65f,1)};runeWaveMaterial=new Material(arrowMaterial){color=new Color(.12f,1.4f,1.6f)};fangMaterial=new Material(arrowMaterial){color=new Color(.45f,.85f,.25f)};sporeMaterial=new Material(arrowMaterial){color=new Color(.68f,.28f,.76f)};arrowMesh=CreateArrowMesh();
        cannonMesh=new Mesh{name="Shared cannonball"};cannonMesh.vertices=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};cannonMesh.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};cannonMesh.RecalculateNormals();cannonMesh.RecalculateBounds();
        sawMesh=CreateSawMesh();
        // A referenced material preserves the instancing variant in standalone builds.
        var shadowMaterial=Resources.Load<Material>("MinionBlobShadow");
        if(shadowMaterial!=null)
        {
            blobMaterial=new Material(shadowMaterial){enableInstancing=true};
            blobMesh=new Mesh{name="Shared minion shadow quad"};
            blobMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            blobMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};blobMesh.triangles=new[]{0,1,2,0,2,3};blobMesh.RecalculateBounds();
        }
    }
    public void Apply(BoardSnapshot snapshot,float interval=.2f,BoardSimulation live=null)
    {
        if(snapshot==null||snapshot.heights.Length!=tiles.Length)return;
        bool measure=snapshot.board!=lastBoard;
        var perf=measure?System.Diagnostics.Stopwatch.StartNew():null;
        if(snapshot.board!=lastBoard)
        {
            foreach(var impact in impacts){impact.line.gameObject.SetActive(false);impactPool.Push(impact);}impacts.Clear();
            foreach(var actor in actors.Values)Release(actor);actors.Clear();foreach(var v in arcaneViews.Values)UnityEngine.Object.Destroy(v.root);arcaneViews.Clear();runePulseSeen.Clear();lastSequence=0;lastBoard=snapshot.board;
            foreach(var flight in flights){flight.root.gameObject.SetActive(false);arrowPool.Push(flight);}flights.Clear();
            if (projectileRoot != null)
            {
                projectileRoot.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(projectileRoot.gameObject);
                projectileRoot = null;
            }
        }
        if(snapshot.sequence<=lastSequence)return;lastSequence=snapshot.sequence;if(!terrainAndTowersOnly)ConsumeKillFeedback(snapshot);towerFrame=snapshot;
        blendTime=0;blendDuration=Mathf.Max(.001f,interval);
        projectileCells.Clear();
        for(int i=0;i<tiles.Length;i++)
        {
            var tile=tiles[i];if(!Mathf.Approximately(tile.SurfaceHeight,snapshot.heights[i]))tile.ApplyViewHeight(snapshot.heights[i]);
            var tower=tile.TowerSlot.Tower;
            bool occupancyChanged=false;
            int kind=snapshot.towerKinds!=null?snapshot.towerKinds[i]:0;
            if(tower!=null&&(!snapshot.towers[i]||(int)TowerIdentity.Read(tower)!=kind))
            {
                if(tower.TryGetComponent<TowerWeaponView>(out var previousWeapon))previousWeapon.ResetShotPose();
                int oldKind=(int)TowerIdentity.Read(tower);tower.gameObject.SetActive(false);tower.transform.SetParent(actorRoot,false);towerPools[oldKind].Push(tower);tower=null;occupancyChanged=true;
            }
            if(snapshot.towers[i]&&tower==null)
            {
                if(kind<0||kind>=towerPools.Length)continue;
                var pool=towerPools[kind];var prefab=progressionPrefabs[kind]!=null?progressionPrefabs[kind]:kind==4?ballistaPrefab:kind==3?cannonPrefab:kind==2?runekeeperPrefab:kind==1?wildfangPrefab:towerPrefab;
                if(prefab==null)continue;
                if(pool.Count>0){tower=pool.Pop();tower.transform.SetParent(tile.TowerSlot.transform,false);tower.transform.localPosition=Vector3.zero;tower.gameObject.SetActive(true);}
                else{tower=UnityEngine.Object.Instantiate(prefab,tile.TowerSlot.transform,false);foreach(var behaviour in tower.GetComponentsInChildren<MonoBehaviour>(true))if(terrainAndTowersOnly||(!(behaviour is FloatingCrystal)&&!(behaviour is SporebornEffects)&&!(behaviour is TowerIdleMotion)))behaviour.enabled=false;}
                tower.transform.localPosition=Vector3.zero;tower.transform.localRotation=Quaternion.identity;
                occupancyChanged=true;
            }
            if(tower!=null)
            {
                var form=progression.Find((TowerKind)kind);
                int maximum=HexRange.Empowered(form?.range??TowerStats.Range((TowerKind)kind),DisplayEmpower(i,HexEmpowerment.Reach)+DisplayUpgrade(i,UpgradeStat.Range));
                TowerRange.Ensure(tower).Configure(form?.attack==TowerAttack.Support?0:maximum,form?.minimumRange??0);
            }
            if(occupancyChanged)tile.RefreshOccupancy();
            sporeViews[i]=tower!=null?tower.GetComponent<SporebornEffects>():null;
            weaponViews[i]=tower!=null?tower.GetComponent<TowerWeaponView>():null;
            if(tower!=null&&weaponViews[i]==null&&!terrainAndTowersOnly)
            {
                weaponViews[i]=tower.gameObject.AddComponent<TowerWeaponView>();
                weaponViews[i].enabled=false;
            }
            bool overheated=progression.Find((TowerKind)kind)?.resource==TowerResource.Heat&&snapshot.upgradeStates?[i]?.overheated==true;
            weaponViews[i]?.SetOverheated(overheated);
            if(tower!=null&&tower.TryGetComponent<TowerIdleMotion>(out var idle))
            {
                idle.Paused=overheated;
                idle.SetCharge(snapshot.runeCharges!=null?snapshot.runeCharges[i]:0,snapshot.runePulses!=null?snapshot.runePulses[i]:0);
            }
            if((TowerKind)kind==TowerKind.RuneWeaver&&!terrainAndTowersOnly)
            {
                int pulse=snapshot.runePulses!=null?snapshot.runePulses[i]:0;
                if(runePulseSeen.TryGetValue(i,out int seenPulse)&&pulse>seenPulse)ShowImpact(tower!=null?tower.transform.TransformPoint(Vector3.up*1.4f):tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+1f)),HexRange.WorldReach(DisplayRange(i)),TowerKind.RuneWeaver,progression.Find(TowerKind.RuneWeaver).pulseDuration);
                runePulseSeen[i]=pulse;
            }
            if (tower != null && tower.ProjectilePreset != null) projectileCells.Add(i);
        }
        double terrainMs=perf?.Elapsed.TotalMilliseconds??0;
        if(terrainAndTowersOnly){UpdateRoad(snapshot);if(measure)Debug.Log($"TD_PERF visual_detail player={snapshot.board} neighbour=True terrain_towers_ms={terrainMs:F1} road_ms={perf.Elapsed.TotalMilliseconds-terrainMs:F1}");return;} // Static neighbour roads reuse revision-based rebuilding.
        if(portalEffects==null)portalEffects=new PortalVisualEffects(Map,snapshot,tiles);
        UpdateEmpowermentMarks();UpdateRoad(snapshot);
        if(measure)Debug.Log($"TD_PERF visual_detail player={snapshot.board} neighbour=False terrain_towers_ms={terrainMs:F1} road_marks_ms={perf.Elapsed.TotalMilliseconds-terrainMs:F1}");
        ApplyArcaneVisuals(snapshot);
        sanctuaryBlessings.Apply(snapshot);
        sunspireHexEffect.Apply(tiles,snapshot.illuminatedHexes);
        if(river!=null)river.SetStyle((RiverCrossingStyle.CrossingStyle)snapshot.riverStyle);
        alive.Clear();
        int count=live!=null?live.Minions.Count:snapshot.orcs.Length;
        for(int enemyIndex=0;enemyIndex<count;enemyIndex++)
        {
            var enemy=live==null?snapshot.orcs[enemyIndex]:null;
            var minion=live!=null?live.Minions[enemyIndex]:null;
            int id=live!=null?minion.id:enemy.id,hp=live!=null?minion.hp:enemy.hp;
            if(hp<=0)continue;
            string monsterId=live!=null?minion.monsterId:enemy.monsterId;
            float visualScale=live!=null?minion.visualScale:enemy.visualScale;
            float yaw=live!=null?minion.yaw:enemy.yaw;
            alive.Add(id);Vector3 target=Map.transform.TransformPoint(live!=null?minion.position:enemy.p);
            if(actors.TryGetValue(id,out var existing)&&existing.monsterId!=monsterId){Release(existing);actors.Remove(id);}
            if(!actors.TryGetValue(id,out var actor))
            {
                if(pools.TryGetValue(monsterId,out var pool)&&pool.Count>0){actor=pool.Pop();actor.root.SetActive(true);}
                else
                {
                    if(!creaturePrefabs.TryGetValue(monsterId,out var prefab))throw new InvalidOperationException("Unknown visual monster ID: "+monsterId);
                    if(!creatureLooks.TryGetValue(monsterId,out var look))throw new InvalidOperationException("Missing presentation for "+monsterId);
                    var root=new GameObject("Minion "+monsterId);root.transform.SetParent(actorRoot,false);root.transform.position=target;
                    var body=UnityEngine.Object.Instantiate(prefab,root.transform,false);
                    foreach(var collider in body.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                    foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
                    // The authored match map used a 0.33m base unit height.
                    float offset=MonsterVisualPreparation.Prepare(body,!look.preserveMaterials&&monsters!=null?monsters.PaletteMaterial:null,.33f,look.heightScale);
                    body.transform.localPosition+=Vector3.up*offset;
                    var animator=root.GetComponentInChildren<Animator>();if(animator!=null&&animator.runtimeAnimatorController==null)animator=null;
                    if(animator!=null){animator.applyRootMotion=false;animator.speed=.8667f;animator.cullingMode=AnimatorCullingMode.CullCompletely;}
                    var renderers=root.GetComponentsInChildren<Renderer>(true);
                    if(monsterId=="scrapling_runner")MonsterVisualPreparation.AddRunnerTrails(root.transform,.33f*look.heightScale);
                    actor=new Actor{monsterId=monsterId,presentation=look,root=root,body=body.transform,bodyBase=body.transform.localPosition,animator=animator,renderers=renderers,shadows=renderers.Select(r=>r.shadowCastingMode).ToArray()};
                }
                actor.runeCount=0;actor.runeMarkPulse=1;
                actor.root.transform.localScale=Vector3.one*visualScale;
                actor.height=actor.renderers.Length>0?actor.renderers.Max(r=>r.bounds.max.y)-actor.root.transform.position.y:.63f;
                actor.root.transform.position=target;actor.root.transform.rotation=Map.transform.rotation*Quaternion.Euler(0,yaw,0);actors.Add(id,actor);
                if(!measure)portalEffects.Arrival(target);
            }
            actor.start=actor.root.transform.position;actor.startRotation=actor.root.transform.rotation;
            float protection=live!=null?minion.guardianRemaining:enemy.guardianRemaining;
            if(protection>0 && actor.guardianVisual==null)
                actor.guardianVisual=GuardianBubbleVisual.Create(actor.root.transform,
                    live!=null?minion.projectileShieldRadius:enemy.projectileShieldRadius,actor.height);
            if(actor.guardianVisual!=null)actor.guardianVisual.SetRemaining(protection);
            actor.shield=live!=null?minion.shield:enemy.shield;
            actor.target=target;actor.rotation=Map.transform.rotation*Quaternion.Euler(0,yaw,0);actor.hp=hp;actor.maxHp=live!=null?minion.maxHp:enemy.maxHp;
            int nextRunes=live!=null?minion.runes.Count:enemy.runes?.Length??0;
            if(nextRunes>actor.runeCount)actor.runeMarkPulse=0;actor.runeCount=nextRunes;
            actor.corruptionCount=live!=null?minion.corruptionStacks:enemy.corruptionStacks;
            int nextHealPulse=live!=null?minion.healPulse:enemy.healPulse;
            if(nextHealPulse!=actor.healPulse)
            {
                if(nextHealPulse>0)
                {
                    if(actor.healingVisual==null)actor.healingVisual=HealingAuraVisual.Create(actor.root.transform);
                    actor.healingVisual.Pulse();
                }
                else if(actor.healingVisual!=null)actor.healingVisual.gameObject.SetActive(false);
                actor.healPulse=nextHealPulse;
            }
            actor.slowed=live!=null?minion.slowRemaining>0:enemy.baseSpeed>0&&enemy.speed<enemy.baseSpeed*(1+enemy.packBonus*.025f+enemy.speedAuraApplied)*.999f;
            ApplySlowMark(actor);
            ApplyRuneMark(actor);
            actor.speed=live!=null?minion.MovementSpeed:enemy.speed;
            if(actor.animator!=null)actor.animator.speed=actor.presentation.animationSpeed*actor.speed/actor.presentation.animationReferenceSpeed;
        }
        removed.Clear();foreach(int id in actors.Keys)if(!alive.Contains(id))removed.Add(id);
        foreach(int id in removed){var actor=actors[id];if(!measure)portalEffects.Departure(actor.target);Release(actor);actors.Remove(id);}
        for(int cell=0;cell<weaponViews.Length;cell++)if(weaponViews[cell]!=null)
        {
            var origin=tiles[cell].transform.position;Actor nearest=null;
            int range=HexRange.Empowered(progression.Find((TowerKind)snapshot.towerKinds[cell])?.range??TowerStats.Range((TowerKind)snapshot.towerKinds[cell]),DisplayEmpower(cell,HexEmpowerment.Reach)+DisplayUpgrade(cell,UpgradeStat.Range));float distance=float.PositiveInfinity;
            if((TowerKind)snapshot.towerKinds[cell]==TowerKind.ScraplingBoomcannon && actors.TryGetValue(weaponTargets[cell],out var tracked))
            {
                var delta=tracked.target-origin;float square=delta.x*delta.x+delta.z*delta.z;
                if(square>=Mathf.Pow(progression.Find(TowerKind.ScraplingBoomcannon)?.minimumRange??0,2)&&square<=distance)nearest=tracked;
            }
            if(nearest==null)
            foreach(var actor in actors.Values){var delta=actor.target-origin;float square=delta.x*delta.x+delta.z*delta.z;if(TowerRange.Contains(tiles[cell].transform,actor.target,range,progression.Find((TowerKind)snapshot.towerKinds[cell])?.minimumRange??0)&&square<=distance){nearest=actor;distance=square;}}
            if(nearest!=null)
            {
                weaponViews[cell].Aim(nearest.target+Vector3.up*.3f);
                foreach(var pair in actors)if(pair.Value==nearest){weaponTargets[cell]=pair.Key;break;}
            }
        }
        int shots=live!=null?live.Shots.Count:snapshot.shots?.Length??0;
        seenShots.TryGetValue(snapshot.board,out int seen);int newest=seen;
        for(int i=0;i<shots;i++)
        {
            int id=live!=null?live.Shots[i].id:snapshot.shots[i].id;
            if(id<=seen)continue;newest=Math.Max(newest,id);
            Vector3 from=live!=null?live.Shots[i].from:snapshot.shots[i].from,end=live!=null?live.Shots[i].to:snapshot.shots[i].to;
            var kind=(TowerKind)(live!=null?(int)live.Shots[i].kind:snapshot.shots[i].kind);
            Vector3 worldFrom = Map.transform.TransformPoint(from);
            Vector3 worldEnd = Map.transform.TransformPoint(end);
            TowerAttack attack = TowerStats.ProjectileAttack(kind, progression.Find(kind));
            int targetId = live != null ? live.Shots[i].targetId : snapshot.shots[i].targetId;
            float duration = live != null ? live.Shots[i].duration : snapshot.shots[i].duration;
            float age = live != null ? live.Shots[i].age : snapshot.shots[i].age;
            if (duration <= 0f) duration = TowerStats.ProjectileFlightTime(kind, attack, from, end);
            if (age >= duration + .16f) continue;
            if (TryShowConfiguredProjectile(worldFrom, worldEnd, kind, attack, targetId, duration, age)) continue;
            if(kind==TowerKind.Sporeborn)
            {
                int source=-1;float nearest=float.MaxValue;
                for(int cell=0;cell<sporeViews.Length;cell++)if(sporeViews[cell]!=null){var delta=tiles[cell].transform.position-(Map.transform.TransformPoint(from));float square=delta.x*delta.x+delta.z*delta.z;if(square<nearest){nearest=square;source=cell;}}
                if(source>=0)
                {
                    if(IsVisible)weaponViews[source]?.PlayShotSound(age);
                    if(actors.TryGetValue(targetId,out var victim)) sporeViews[source].PlayAttack(GetProjectileAnchor(victim), duration, age);
                    else sporeViews[source].PlayAttack(worldEnd, duration, age);
                }
            }
            else LaunchArrow(worldFrom,worldEnd,kind,attack,targetId,duration,age);
        }
        seenShots[snapshot.board]=newest;
        foreach(var beam in beamViews)if(beam!=null)beam.target=0;
        if(live!=null)
        {
            for(int cell=0;cell<live.BeamTargets.Length;cell++)if(live.BeamTargets[cell]>0)
                SetBeam(cell,live.BeamTargets[cell],live.Definition.Cells[cell].position+Vector3.up*(live.Heights[cell]+TowerStats.MuzzleHeight(TowerKind.Runekeeper)),live.BeamEnds[cell]);
        }
        else if(snapshot.beams!=null)foreach(var beam in snapshot.beams)SetBeam(beam.cell,beam.target,beam.from,beam.to);
    }
    private static Transform GetProjectileAnchor(Actor actor)
    {
        if (actor.projectileAnchor == null)
        {
            actor.projectileAnchor = new GameObject("Projectile contact anchor").transform;
            actor.projectileAnchor.SetParent(actor.root.transform, false);
            actor.projectileAnchor.localPosition = Vector3.up * Mathf.Clamp(actor.height * .60f, .1f, .45f);
        }
        return actor.projectileAnchor;
    }

    private static Vector3 ContactPoint(Actor actor, Vector3 from, out Vector3 normal)
    {
        Vector3 center = GetProjectileAnchor(actor).position;
        normal = Vector3.ProjectOnPlane(from - center, Vector3.up).normalized;
        return center + normal * Mathf.Clamp(actor.height * .23f, .07f, .19f);
    }

    private bool TryShowConfiguredProjectile(Vector3 from, Vector3 to, TowerKind kind, TowerAttack attack,
        int targetId, float duration, float age)
    {
        if (projectileRoot != null && projectileRoot.childCount >= MaxProjectileEffects) return false;

        int source = -1;
        float closest = .25f;
        foreach (int cell in projectileCells)
        {
            var tower = tiles[cell].TowerSlot.Tower;
            if (TowerIdentity.Read(tower) != kind) continue;
            Vector3 offset = tiles[cell].transform.position - from;
            float distance = offset.x * offset.x + offset.z * offset.z;
            if (distance >= closest) continue;
            source = cell;
            closest = distance;
        }
        if (source < 0) return false;

        if (projectileRoot == null)
        {
            projectileRoot = new GameObject("Tower Projectile Effects").transform;
            projectileRoot.SetParent(actorRoot, false);
        }
        var sourceTower = tiles[source].TowerSlot.Tower;
        var preset = sourceTower.ProjectilePreset;
        var muzzle = sourceTower.ProjectileMuzzle;
        bool pierce = attack == TowerAttack.Pierce;
        float groundHeight = to.y - .3f;
        weaponViews[source]?.Aim(to);
        if(IsVisible)weaponViews[source]?.PlayShot(age);
        Transform contact = null;
        Vector3 normal = Vector3.zero;
        if (preset.groundImpact) to.y = groundHeight;
        // Piercing bolts keep their resolved flight endpoint and ground finish.
        else if (!pierce && actors.TryGetValue(targetId, out var actor))
        {
            contact = GetProjectileAnchor(actor);
            to = ContactPoint(actor, muzzle != null ? muzzle.position : from, out normal);
        }
        ProjectileLabShot.Launch(projectileRoot, preset, muzzle != null ? muzzle.position : from, to,
            contact, normal, endpointResolved: pierce, groundHeight: groundHeight,
            flightDuration: duration, flightAge: age, stickToContactOnly: attack == TowerAttack.Arrow &&
                preset.shape == ProjectilePreset.Shape.Arrow && preset.arrowStickTime > 0f);
        return true;
    }
    private void SetBeam(int cell,int target,Vector3 from,Vector3 to)
    {
        if(cell<0||cell>=beamViews.Length)return;
        var tower=tiles[cell].TowerSlot.Tower;
        bool starter = TowerIdentity.Read(tower) == TowerKind.Runekeeper;
        var beam = beamViews[cell];
        if (beam == null || beam.starter != starter)
        {
            beam?.visual.Dispose();
            beamViews[cell] = beam = new BeamView
            {
                starter = starter,
                visual = starter ? new TowerLaserBeam(actorRoot, TowerLaserBeam.StarterWidth,
                    intensity: TowerLaserBeam.StarterIntensity, spread: TowerLaserBeam.StarterSpread) : new TowerLaserBeam(actorRoot)
            };
        }
        beam.target=target;beam.from=from;beam.to=to;
        if(IsVisible&&Time.unscaledTime>=beam.nextSound)
        {
            weaponViews[cell]?.PlayShotSound(0f);
            beam.nextSound=Time.unscaledTime+.6f;
        }
        if(beam.tower!=tower){beam.tower=tower;beam.crystal=tower!=null?tower.GetComponent<FloatingCrystal>():null;}
    }
    private sealed class ArcaneView
    {
        public GameObject root;public LineRenderer orbit,flight;public int collected,spent,stored;public bool ready,initialized,queuedSpend;public Vector3 queuedTo;
        public float age=-1;public Vector3 from,to,center;
    }
    private readonly Dictionary<int,ArcaneView> arcaneViews=new Dictionary<int,ArcaneView>();
    private LineRenderer RuneIndicator(string name,Transform parent)
    {
        var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(parent,false);var line=go.GetComponent<LineRenderer>();
        line.sharedMaterial=runeMaterial;line.useWorldSpace=false;line.positionCount=5;line.startWidth=line.endWidth=.027f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
        for(int p=0;p<5;p++){float a=p*Mathf.PI*.5f;line.SetPosition(p,new Vector3(Mathf.Sin(a)*.09f,Mathf.Cos(a)*.13f,0));}
        return line;
    }
    private void ApplyArcaneVisuals(BoardSnapshot snapshot)
    {
        for(int cell=0;cell<tiles.Length;cell++)
        {
            var state=snapshot.upgradeStates?[cell];bool active=snapshot.towers[cell]&&state!=null&&(state.applied.Contains("spell_resonance")||state.applied.Contains("unstable_energy"));
            if(!active){if(arcaneViews.TryGetValue(cell,out var old))old.root.SetActive(false);continue;}
            if(!arcaneViews.TryGetValue(cell,out var view))
            {
                var go=new GameObject("Runekeeper enchantment Runes");go.transform.SetParent(actorRoot,false);
                view=new ArcaneView{root=go};view.orbit=RuneIndicator("Stored Rune",go.transform);view.flight=RuneIndicator("Travelling Rune",go.transform);view.flight.gameObject.SetActive(false);arcaneViews[cell]=view;
            }
            view.root.SetActive(true);view.center=tiles[cell].transform.position+Vector3.up*(tiles[cell].SurfaceHeight+.85f);
            bool collectedNow=view.initialized&&state.resonanceCollected>view.collected;
            if(collectedNow){view.from=Map.transform.TransformPoint(state.resonanceOrigin)+Vector3.up*.35f;view.to=view.center;view.age=0;}
            if(view.initialized&&state.resonanceSpent>view.spent)
            {
                var destination=actors.TryGetValue(weaponTargets[cell],out var target)?target.target+Vector3.up*.2f:view.center+Map.transform.forward;
                if(collectedNow||view.age>=0){view.queuedSpend=true;view.queuedTo=destination;}else{view.from=view.center;view.to=destination;view.age=0;}
            }
            view.collected=state.resonanceCollected;view.spent=state.resonanceSpent;view.stored=state.resonanceStored;view.initialized=true;
            var unstable=progression.shardUpgrades.definitions.FirstOrDefault(d=>d.id=="unstable_energy");view.ready=state.applied.Contains("unstable_energy")&&state.unstableCharge>=(unstable?.duration??5);
            view.orbit.gameObject.SetActive(view.stored>0||view.ready);
        }
    }
    private void StepArcaneVisuals(float dt,Camera camera)
    {
        foreach(var v in arcaneViews.Values)
        {
            if(!v.root.activeSelf)continue;float angle=Time.time*2.7f;
            v.orbit.transform.position=v.center+new Vector3(Mathf.Cos(angle)*.31f,.04f*Mathf.Sin(angle*2),Mathf.Sin(angle)*.31f);
            v.orbit.transform.localScale=Vector3.one*(v.ready?1.3f:1f+Mathf.Min(v.stored,5)*.08f);
            if(camera!=null)v.orbit.transform.rotation=v.flight.transform.rotation=camera.transform.rotation;
            if(v.age<0)continue;v.age+=dt;float t=Mathf.Clamp01(v.age/.55f);v.flight.gameObject.SetActive(t<1);
            v.flight.transform.position=Vector3.Lerp(v.from,v.to,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.3f);
            v.flight.transform.localScale=Vector3.one*Mathf.Lerp(1,.6f,t);if(t>=1){if(v.queuedSpend){v.queuedSpend=false;v.from=v.center;v.to=v.queuedTo;v.age=0;}else v.age=-1;}
        }
    }
    private readonly Dictionary<int,int> runePulseSeen=new Dictionary<int,int>();
    private int DisplayRange(int cell)=>HexRange.Empowered(progression.Find((TowerKind)towerFrame.towerKinds[cell])?.range??2,DisplayEmpower(cell,HexEmpowerment.Reach)+DisplayUpgrade(cell,UpgradeStat.Range));
    private void ApplySlowMark(Actor actor)
    {
        if(actor.slowed&&actor.slowMark==null)
        {
            if(slowMarkerMaterial==null)
            {
                slowMarkerMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){name="Slow root marker"};
                var colour=new Color(.65f,1f,.32f);
                if(slowMarkerMaterial.HasProperty("_BaseColor"))slowMarkerMaterial.SetColor("_BaseColor",colour);
                if(slowMarkerMaterial.HasProperty("_Color"))slowMarkerMaterial.SetColor("_Color",colour);
            }
            var go=new GameObject("Slowed root marker",typeof(LineRenderer));go.transform.SetParent(actor.root.transform,false);
            var line=go.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=false;
            line.sharedMaterial=slowMarkerMaterial;line.startWidth=line.endWidth=.025f;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            var points=new[]{new Vector3(0,.15f,0),new Vector3(0,.02f,0),new Vector3(-.12f,.09f,0),new Vector3(0,.02f,0),new Vector3(.12f,.09f,0),new Vector3(0,.02f,0),new Vector3(0,-.05f,0),new Vector3(-.13f,-.15f,0),new Vector3(-.07f,-.10f,0),new Vector3(-.14f,-.07f,0),new Vector3(-.07f,-.10f,0),new Vector3(0,-.05f,0),new Vector3(0,-.17f,0),new Vector3(0,-.05f,0),new Vector3(.13f,-.15f,0),new Vector3(.07f,-.10f,0),new Vector3(.14f,-.07f,0)};
            line.positionCount=points.Length;line.SetPositions(points);actor.slowMark=line;
        }
        if(actor.slowMark==null)return;
        actor.slowMark.gameObject.SetActive(actor.slowed);
        actor.slowMark.transform.localPosition=Vector3.up*(actor.height+.28f);
    }
    private void ApplyRuneMark(Actor actor)
    {
        if(actor.shield>0&&actor.shieldVisual==null)actor.shieldVisual=SporeShieldVisual.Create(actor.root.transform,actor.height/Mathf.Max(.01f,actor.root.transform.lossyScale.y)+.12f);
        if(actor.shieldVisual!=null)actor.shieldVisual.gameObject.SetActive(actor.shield>0);
        if(actor.runeCount>0&&actor.runeMark==null)
        {
            var go=new GameObject("Stacked enemy Runes",typeof(LineRenderer));go.transform.SetParent(actor.root.transform,false);
            var line=go.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=false;line.sharedMaterial=runeMaterial;line.startWidth=line.endWidth=.027f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;actor.runeMark=line;
        }
        if(actor.corruptionCount>0&&actor.corruptionMark==null)
        {
            var go=new GameObject("Arcane Corruption",typeof(LineRenderer));go.transform.SetParent(actor.root.transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=runeMaterial;line.loop=true;line.useWorldSpace=false;line.positionCount=12;line.startWidth=line.endWidth=.019f;line.shadowCastingMode=ShadowCastingMode.Off;actor.corruptionMark=line;
            for(int p=0;p<12;p++){float a=p*Mathf.PI/6;line.SetPosition(p,new Vector3(Mathf.Cos(a)*.19f,.08f,Mathf.Sin(a)*.19f));}
        }
        if(actor.corruptionMark!=null)actor.corruptionMark.gameObject.SetActive(actor.corruptionCount>0);
        if(actor.runeMark==null)return;
        actor.runeMark.gameObject.SetActive(actor.runeCount>0);
        actor.runeMark.transform.localPosition=Vector3.up*(actor.height+.12f);
        int marks=Mathf.Min(actor.runeCount,6);actor.runeMark.positionCount=marks*5;
        for(int i=0;i<marks;i++)for(int j=0;j<5;j++)
        {
            float angle=j*Mathf.PI*.5f;float x=(i-(marks-1)*.5f)*.15f;
            actor.runeMark.SetPosition(i*5+j,new Vector3(x+Mathf.Sin(angle)*.065f,Mathf.Cos(angle)*.09f,0));
        }
    }
    private void LaunchArrow(Vector3 from,Vector3 to,TowerKind kind,TowerAttack attack,int targetId,float duration,float age)
    {
        Flight flight;
        if(arrowPool.Count>0){flight=arrowPool.Pop();flight.root.gameObject.SetActive(true);}
        else
        {
            var root=new GameObject("Flying arrow",typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(actorRoot,false);
            root.GetComponent<MeshFilter>().sharedMesh=arrowMesh;var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=arrowMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;flight=new Flight{root=root.transform};
        }
        flight.from=from;flight.to=to;flight.age=age;flight.kind=kind;flight.attack=attack;
        flight.targetId=targetId;flight.duration=duration;flight.landed=false;
        float nearest=float.MaxValue;ModularTower aiming=null;foreach(var tile in tiles){var delta=tile.transform.position-from;float distance=delta.x*delta.x+delta.z*delta.z;if(tile.TowerSlot.Tower!=null&&distance<nearest){nearest=distance;aiming=tile.TowerSlot.Tower;}}
        if(aiming!=null&&aiming.TryGetComponent<TowerWeaponView>(out var weapon)){weapon.Aim(to);if(IsVisible)weapon.PlayShot(age);}
        flight.root.GetComponent<MeshFilter>().sharedMesh=(progression.Find(kind)?.attack==TowerAttack.Splash||kind==TowerKind.Cannon)?cannonMesh:arrowMesh;flight.root.localScale=Vector3.one*((progression.Find(kind)?.attack==TowerAttack.Splash||kind==TowerKind.Cannon)?.12f:kind==TowerKind.Ballista||kind==TowerKind.SunArbalest?1.5f:1f);flight.root.GetComponent<MeshRenderer>().sharedMaterial=kind==TowerKind.Cannon?cannonMaterial:progression.Find(kind)?.trait==3?sporeMaterial:progression.Find(kind)?.trait==2?runeMaterial:progression.Find(kind)?.trait==1?fangMaterial:arrowMaterial;
        if(kind==TowerKind.ArcaneBurst)flight.root.localScale=Vector3.one*.2f;
        if(kind==TowerKind.ScraplingBoomcannon)flight.root.GetComponent<MeshRenderer>().sharedMaterial=cannonMaterial;
        if(kind==TowerKind.ScraplingSawspitter){flight.root.GetComponent<MeshFilter>().sharedMesh=sawMesh;flight.root.localScale=Vector3.one;}
        flight.root.position=from;flight.root.rotation=Quaternion.LookRotation((to-from).sqrMagnitude>.00001f?to-from:Vector3.forward);
        flights.Add(flight);
    }
    private void ShowImpact(Vector3 center,float radius=TowerStats.SplashRadius,TowerKind kind=TowerKind.Cannon,float duration=-1)
    {
        Impact impact;if(impactPool.Count>0){impact=impactPool.Pop();impact.line.gameObject.SetActive(true);}else{var go=new GameObject("Cannon blast radius");go.transform.SetParent(actorRoot,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=arrowMaterial;line.loop=true;line.positionCount=40;line.useWorldSpace=true;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;var flash=new GameObject("Blast flash",typeof(MeshFilter),typeof(MeshRenderer));flash.transform.SetParent(go.transform,false);flash.GetComponent<MeshFilter>().sharedMesh=cannonMesh;flash.GetComponent<MeshRenderer>().sharedMaterial=arrowMaterial;flash.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;impact=new Impact{line=line,flash=flash.transform};}
        var material=kind==TowerKind.RuneWeaver?runeWaveMaterial:progression.Find(kind)?.trait==3?sporeMaterial:progression.Find(kind)?.trait==2?runeMaterial:progression.Find(kind)?.trait==1?fangMaterial:arrowMaterial;impact.line.sharedMaterial=material;impact.flash.GetComponent<MeshRenderer>().sharedMaterial=material;
        impact.age=0;impact.center=center;impact.radius=radius;impact.runePulse=kind==TowerKind.RuneWeaver;impact.duration=duration>0?duration:impact.runePulse?1.2f:.4f;
        if(impact.runePulse&&impact.echo==null)
        {
            var go=new GameObject("Golden pulse edge",typeof(LineRenderer));go.transform.SetParent(impact.line.transform,false);var line=go.GetComponent<LineRenderer>();
            line.loop=true;line.positionCount=40;line.useWorldSpace=true;line.sharedMaterial=arrowMaterial;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;impact.echo=line;
        }
        if(impact.echo!=null)impact.echo.gameObject.SetActive(impact.runePulse);impact.flash.gameObject.SetActive(!impact.runePulse);impact.flash.position=center;impact.flash.localScale=Vector3.one*.6f;impact.line.startWidth=impact.line.endWidth=.085f;
        float initialRadius=radius*.25f;
        for(int i=0;i<40;i++){float angle=i*Mathf.PI*2/40;impact.line.SetPosition(i,impact.runePulse?center:center+new Vector3(Mathf.Sin(angle)*initialRadius,-.26f,Mathf.Cos(angle)*initialRadius));if(impact.runePulse)impact.echo.SetPosition(i,center);}impacts.Add(impact);
    }
    private static Mesh CreateArrowMesh()
    {
        var vertices=new Vector3[13];var triangles=new int[36];int t=0;
        for(int i=0;i<4;i++)
        {
            float angle=i*Mathf.PI*.5f;var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
            vertices[i]=radial*.022f+Vector3.back*.45f;vertices[i+4]=radial*.022f;vertices[i+8]=radial*.085f;int next=(i+1)%4;
            triangles[t++]=i;triangles[t++]=next;triangles[t++]=i+4;
            triangles[t++]=next;triangles[t++]=next+4;triangles[t++]=i+4;
            triangles[t++]=i+8;triangles[t++]=next+8;triangles[t++]=12;
        }
        vertices[12]=Vector3.forward*.18f;
        var mesh=new Mesh{name="Shared low-poly arrow"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    private static Mesh CreateSawMesh()
    {
        const int sides=48;var vertices=new Vector3[sides*2+2];var triangles=new int[sides*12];int index=0;
        for(int face=0;face<2;face++)
        {
            int center=sides*2+face;vertices[center]=new Vector3(0,0,face==0?-.018f:.018f);
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides,radius=i%4<2?.14f:.18f;
                vertices[face*sides+i]=new Vector3(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,vertices[center].z);
                int a=face*sides+i,b=face*sides+(i+1)%sides;
                triangles[index++]=center;triangles[index++]=face==0?b:a;triangles[index++]=face==0?a:b;
            }
        }
        for(int i=0;i<sides;i++)
        {
            int a=i,b=(i+1)%sides;
            triangles[index++]=a;triangles[index++]=b;triangles[index++]=a+sides;
            triangles[index++]=b;triangles[index++]=b+sides;triangles[index++]=a+sides;
        }
        var mesh=new Mesh{name="Scraplings twelve-tooth flying saw"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    private readonly Dictionary<int,BoardSnapshot.Orc> playbackTargets=new Dictionary<int,BoardSnapshot.Orc>();
    private void InterpolateRemote(BoardSnapshot from,BoardSnapshot to,float blend)
    {
        playbackTargets.Clear();
        foreach(var unit in to.orcs)playbackTargets[unit.id]=unit;
        foreach(var unit in from.orcs)
        {
            if(!actors.TryGetValue(unit.id,out var actor))continue;
            var destination=playbackTargets.TryGetValue(unit.id,out var next)?next:unit;
            actor.root.transform.position=Map.transform.TransformPoint(Vector3.Lerp(unit.p,destination.p,blend));
            actor.root.transform.rotation=Map.transform.rotation*Quaternion.Slerp(Quaternion.Euler(0,unit.yaw,0),Quaternion.Euler(0,destination.yaw,0),blend);
        }
    }
    public void Update(float dt,Camera camera=null,BoardSnapshot playbackFrom=null,BoardSnapshot playbackTo=null,float playbackBlend=0)
    {
        if(!IsVisible||terrainAndTowersOnly)return;
        portalEffects?.Tick();
        sunspireHexEffect.Tick(dt);
        sanctuaryBlessings.Step(dt);
        StepArcaneVisuals(dt,camera);
        foreach(var actor in actors.Values)if(actor.runeMark!=null&&actor.runeCount>0)
        {
            actor.runeMarkPulse+=dt;float pop=Mathf.Sin(Mathf.Clamp01(actor.runeMarkPulse/.4f)*Mathf.PI);
            actor.runeMark.transform.localScale=Vector3.one*(1+pop*.65f);
            actor.runeMark.startWidth=actor.runeMark.endWidth=.027f+pop*.025f;
            actor.runeMark.transform.rotation=camera!=null?camera.transform.rotation:Quaternion.identity;
        }
        foreach(var actor in actors.Values)if(actor.slowed&&actor.slowMark!=null)
        {
            actor.slowMark.transform.rotation=camera!=null?camera.transform.rotation:Quaternion.identity;
            actor.slowMark.transform.localScale=Vector3.one*(1f+.08f*Mathf.Sin(Time.unscaledTime*5f));
        }
        foreach(var weapon in weaponViews)if(weapon!=null)weapon.Step(dt);
        for(int i=flights.Count-1;i>=0;i--)
        {
            var flight=flights[i];flight.age+=dt;
            actors.TryGetValue(flight.targetId,out var victim);
            if (flight.landed && victim != null && flight.age < flight.duration + .68f)
            {
                var contact = GetProjectileAnchor(victim);
                flight.root.SetPositionAndRotation(contact.TransformPoint(flight.contactPoint),contact.rotation*flight.contactRotation);
                continue;
            }
            if (!flight.landed && victim != null && TowerStats.TracksProjectileTarget(flight.kind,flight.attack,progression.Find(flight.kind))) flight.to=ContactPoint(victim,flight.from,out _);
            float progress=Mathf.Clamp01(flight.age/flight.duration);
            float arc=flight.kind==TowerKind.Cannon||flight.kind==TowerKind.ScraplingBoomcannon?.65f:flight.attack==TowerAttack.Pierce?0:.25f;
            Vector3 point=Vector3.Lerp(flight.from,flight.to,progress)+Vector3.up*(4f*arc*progress*(1f-progress));
            Vector3 tangent=flight.to-flight.from+Vector3.up*(4f*arc*(1f-2f*progress));
            flight.root.position=point;if(tangent.sqrMagnitude>.00001f)flight.root.rotation=Quaternion.LookRotation(tangent);
            if(flight.kind==TowerKind.ScraplingSawspitter)flight.root.rotation*=Quaternion.AngleAxis(flight.age*1100f,Vector3.forward);
            if(progress<1)continue;
            if (!flight.landed && victim != null && flight.attack == TowerAttack.Arrow)
            {
                var contact = GetProjectileAnchor(victim);
                flight.root.position -= flight.root.forward * .18f * flight.root.localScale.z;
                flight.contactPoint = contact.InverseTransformPoint(flight.root.position);
                flight.contactRotation = Quaternion.Inverse(contact.rotation) * flight.root.rotation;
                flight.landed = true;
                continue;
            }
            if(flight.attack==TowerAttack.Splash)ShowImpact(flight.to,progression.Find(flight.kind)?.splashRadius??TowerStats.SplashRadius,flight.kind);
            flight.root.gameObject.SetActive(false);arrowPool.Push(flight);flights.RemoveAt(i);
        }
        for(int i=impacts.Count-1;i>=0;i--)
        {
            var impact=impacts[i];impact.age+=dt;float fade=impact.age/impact.duration;
            float remaining=Mathf.Clamp01(1f-fade);
            impact.flash.localScale=Vector3.one*(.6f*remaining*remaining);
            impact.line.startWidth=impact.line.endWidth=(impact.runePulse?.23f:.085f)*(impact.runePulse?Mathf.Clamp01((1-fade)*4):Mathf.Max(0,1-fade));
            if(!impact.runePulse)
            {
                float radius=impact.radius*(1f-.75f*remaining*remaining*remaining);
                for(int point=0;point<40;point++)
                {
                    float angle=point*Mathf.PI*2/40;
                    impact.line.SetPosition(point,impact.center+new Vector3(Mathf.Sin(angle)*radius,-.26f,Mathf.Cos(angle)*radius));
                }
            }
            else
            {
                float expansion=Mathf.Clamp01(fade);
                impact.echo.startWidth=impact.echo.endWidth=.07f*Mathf.Clamp01((1-fade)*4);
                for(int point=0;point<40;point++)
                {
                    float angle=point*Mathf.PI*2/40;var direction=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    var surface=impact.center+direction*(impact.radius*expansion);
                    impact.line.SetPosition(point,surface);
                    float gap=impact.radius*.055f*Mathf.SmoothStep(0f,1f,Mathf.Clamp01(expansion*6f));
                    impact.echo.SetPosition(point,surface+Vector3.up*.025f-direction*gap);
                }
            }
            if(fade>=1){impact.line.gameObject.SetActive(false);impactPool.Push(impact);impacts.RemoveAt(i);}
        }
        UpdateDeathEffects(dt);
        blendTime+=dt;float factor=Mathf.Clamp01(blendTime/blendDuration);
        foreach(var actor in actors.Values)
        {
            actor.root.transform.position=Vector3.Lerp(actor.start,actor.target,factor);actor.root.transform.rotation=Quaternion.RotateTowards(actor.root.transform.rotation,actor.rotation,160f*dt);
            if(actor.animator==null&&dt>0)actor.body.localPosition=actor.bodyBase+Vector3.up*(Mathf.Abs(Mathf.Sin(Time.unscaledTime*actor.speed*9f))* .04f);
        }
        if(playbackFrom!=null&&playbackTo!=null)InterpolateRemote(playbackFrom,playbackTo,playbackBlend);
        foreach(var beam in beamViews)if(beam!=null)
        {
            if(beam.target<=0){beam.visual.Hide();continue;}
            Vector3 from=beam.crystal!=null&&beam.crystal.Crystal!=null?beam.crystal.Crystal.position:Map.transform.TransformPoint(beam.from);
            Vector3 to=actors.TryGetValue(beam.target,out var actor)?ContactPoint(actor,from,out _):Map.transform.TransformPoint(beam.to);
            beam.visual.Show(from,to,dt);
        }
        if(camera!=null&&Time.unscaledTime>=nextDetailUpdate)
        {
            nextDetailUpdate=Time.unscaledTime+.25f;
            foreach(var actor in actors.Values)
            {
                Vector3 p=camera.WorldToViewportPoint(actor.root.transform.position+Vector3.up*.4f);
                bool visible=p.z>0&&p.x>-.1f&&p.x<1.1f&&p.y>-.1f&&p.y<1.1f;
                bool cheap=MatchPerformanceOverlay.CheapMinions;
                if(actor.animator!=null){actor.animator.cullingMode=cheap?AnimatorCullingMode.CullCompletely:AnimatorCullingMode.AlwaysAnimate;actor.animator.enabled=!cheap||visible;}
                bool shadows=!cheap||blobMaterial==null;
                for(int r=0;r<actor.renderers.Length;r++)actor.renderers[r].shadowCastingMode=shadows?actor.shadows[r]:ShadowCastingMode.Off;
            }
        }
        if(camera!=null&&MatchPerformanceOverlay.CheapMinions&&blobMaterial!=null)
        {
            int count=0;
            foreach(var actor in actors.Values)
            {
                var position=actor.root.transform.position+Vector3.up*.025f;
                blobMatrices[count++]=Matrix4x4.TRS(position,Quaternion.identity,new Vector3(.85f,1,.6f));
                if(count==blobMatrices.Length){DrawBlobs(count,camera);count=0;}
            }
            if(count>0)DrawBlobs(count,camera);
        }
    }
    private void DrawBlobs(int count,Camera camera)
    {
        if(SystemInfo.supportsInstancing)
            Graphics.DrawMeshInstanced(blobMesh,0,blobMaterial,blobMatrices,count,null,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
        else for(int i=0;i<count;i++)Graphics.DrawMesh(blobMesh,blobMatrices[i],blobMaterial,0,camera,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
    }
    public void DrawBars(Camera camera, Func<int, string> towerTooltip = null, bool showTowerTooltip = true)
    {
        if(!IsVisible||terrainAndTowersOnly)return;
        if(Event.current.type!=EventType.Repaint)return;
        var colour=GUI.color;
        foreach(var actor in actors.Values)
        {
            if(actor.hp>=actor.maxHp)continue;Vector3 screen=camera.WorldToScreenPoint(actor.root.transform.position+Vector3.up*(actor.height+.12f));if(screen.z<=0)continue;
            var rect=new Rect(screen.x-18,Screen.height-screen.y,36,4);GUI.color=Color.black;GUI.DrawTexture(rect,Texture2D.whiteTexture);rect.width*=actor.hp/(float)Mathf.Max(1,actor.maxHp);GUI.color=new Color(.3f,.9f,.25f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }
        GUI.color=colour;
        if (showTowerTooltip) DrawTowerLabels(camera, towerTooltip);
    }
    private void DrawTowerLabels(Camera camera, Func<int, string> towerTooltip)
    {
        if(towerFrame==null)return;
        string gemHint=null;
        for(int cell=0;cell<tiles.Length;cell++)
        {
            if(!towerFrame.towers[cell])continue;
            var state=towerFrame.upgradeStates?[cell];var rules=progression.shardUpgrades;
            var position=tiles[cell].transform.TransformPoint(new Vector3(0,tiles[cell].SurfaceHeight+2.2f,0));
            var screen=camera.WorldToScreenPoint(position);if(screen.z<=0)continue;
            var filled=(state?.applied??Array.Empty<string>()).Select(id=>rules.definitions.FirstOrDefault(d=>d.id==id)).Where(d=>d!=null&&d.slotConsumption>0).SelectMany(d=>Enumerable.Repeat(d,d.slotConsumption)).ToArray();
            var form=progression.Find((TowerKind)towerFrame.towerKinds[cell]);
            if(state!=null&&form!=null&&form.resource!=TowerResource.None)
            {
                bool heat=form.resource==TowerResource.Heat;
                var resourceScreen=screen;
                {
                    var heatPosition=tiles[cell].transform.TransformPoint(new Vector3(0,tiles[cell].SurfaceHeight+TowerStats.MuzzleHeight(form.kind)+.25f,0));
                    resourceScreen=camera.WorldToScreenPoint(heatPosition);
                }
                float resourceCapacity=rules.ResourceCapacity(form,rules.Modifier(state,UpgradeStat.ResourceCapacity));
                if(!heat)DrawSeedCircles(resourceScreen,state.resource,resourceCapacity);
                else
                {
                    var bar=new Rect(resourceScreen.x-24,Screen.height-resourceScreen.y-18,48,6);
                    var oldColor=GUI.color;GUI.color=new Color(.025f,.03f,.04f,.9f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
                    var fill=new Rect(bar.x+1,bar.y+1,(bar.width-2)*Mathf.Clamp01(state.resource/Mathf.Max(.01f,resourceCapacity)),bar.height-2);
                    GUI.color=state.overheated?new Color(1,.15f,.05f):new Color(1,.55f,.08f);GUI.DrawTexture(fill,Texture2D.whiteTexture);GUI.color=oldColor;

                }
            }
            if(state?.applied==null||state.applied.Length==0)continue;
            int capacity=rules.Capacity(state);
            for(int slot=0;slot<capacity;slot++)
            {
                var center=new Vector2(screen.x+(slot-(capacity-1)*.5f)*13,Screen.height-screen.y);
                DrawShard(center,slot<filled.Length,slot<filled.Length?TowerPresentation.TraitColour(filled[slot].shardTraits[0]):Color.gray);
                var pointer=TowerPresentation.Pointer;
                if(new Rect(center.x-6,center.y-7,12,14).Contains(new Vector2(pointer.x,Screen.height-pointer.y)))gemHint=slot<filled.Length?filled[slot].name+"\n"+filled[slot].description:"Empty upgrade slot";
            }
        }
        bool overUI=UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        if(gemHint!=null&&!overUI)TowerPresentation.DrawTooltip(gemHint);
    }

    float DisplayUpgrade(int cell,UpgradeStat stat)=>progression.shardUpgrades.Modifier(towerFrame?.upgradeStates?[cell],stat);
    float DisplayAuraBonus(int cell,bool speed=false)
    {
        if(towerFrame==null||!towerFrame.towers[cell]||progression.Find((TowerKind)towerFrame.towerKinds[cell])?.attack==TowerAttack.Support)return 0;
        float best=0;
        for(int source=0;source<tiles.Length;source++)
        {
            if(source==cell||!towerFrame.towers[source]||HexRange.Distance(tiles[source].GridPosition,tiles[cell].GridPosition)>1+Mathf.RoundToInt(DisplayUpgrade(source,UpgradeStat.AuraRadius)))continue;
            float contribution=progression.shardUpgrades.AuraContribution((TowerKind)towerFrame.towerKinds[source],towerFrame.upgradeStates?[source],speed);
            best=Mathf.Max(best,contribution);
        }
        return best*(1+DisplayUpgrade(cell,UpgradeStat.IncomingBuff));
    }
    string UpgradeHint(int cell)
    {
        var state=towerFrame?.upgradeStates?[cell];if(state==null)return "";
        string hint=$"\nSlots: {progression.shardUpgrades.UsedSlots(state)}/{progression.shardUpgrades.Capacity(state)}"+(state.applied.Length>0?"\nUpgrades: "+string.Join(", ",state.applied.Select(id=>progression.shardUpgrades.definitions.FirstOrDefault(d=>d.id==id) is ShardUpgradeDefinition d?d.name:id)):"");
        var form=progression.Find((TowerKind)towerFrame.towerKinds[cell]);
        if(form!=null&&form.resource!=TowerResource.None)hint+=$"\n{(form.resource==TowerResource.Heat?"Heat":"Seeds")}: {state.resource:0.0}"+(state.overheated?" Ã‚Â· Cooling down":"");
        return hint;
    }
    private Texture2D seedCircleTexture;
    private void DrawSeedCircles(Vector3 screen,float resource,float capacity)
    {
        if(seedCircleTexture==null)
        {
            const int size=32;
            seedCircleTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Seed slot circle",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float distance=new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude;
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(size*.5f-.5f-distance));
            }
            seedCircleTexture.SetPixels(pixels);seedCircleTexture.Apply(false,true);
        }
        var oldColor=GUI.color;
        int slots=Mathf.CeilToInt(capacity);
        for(int i=0;i<slots;i++)
        {
            int row=i/8,columns=Mathf.Min(8,slots-row*8);
            var circle=new Rect(screen.x+(i%8-(columns-1)*.5f)*13-5,Screen.height-screen.y-18+row*13,10,10);
            GUI.color=new Color(.48f,.36f,.59f,.95f);GUI.DrawTexture(circle,seedCircleTexture);
            var inner=new Rect(circle.x+1,circle.y+1,8,8);
            GUI.color=new Color(.075f,.045f,.1f,.95f);GUI.DrawTexture(inner,seedCircleTexture);
            if(resource<i+1)continue;
            GUI.color=new Color(.76f,.48f,1);
            GUI.DrawTexture(inner,seedCircleTexture);
        }
        GUI.color=oldColor;
    }

    private static void DrawShard(Vector2 center,bool filled,Color trait)
    {
        var matrix=GUI.matrix;var colour=GUI.color;
        GUIUtility.RotateAroundPivot(45,center);GUI.color=new Color(.75f,.82f,.9f);GUI.DrawTexture(new Rect(center.x-5,center.y-5,10,10),Texture2D.whiteTexture);
        GUI.color=filled?trait:new Color(.07f,.1f,.15f);GUI.DrawTexture(new Rect(center.x-3.5f,center.y-3.5f,7,7),Texture2D.whiteTexture);
        GUI.matrix=matrix;GUI.color=colour;
    }
    public void Dispose(){if(slowMarkerMaterial!=null)UnityEngine.Object.Destroy(slowMarkerMaterial);if(seedCircleTexture!=null)UnityEngine.Object.Destroy(seedCircleTexture);foreach(var material in portalFrameMaterials)UnityEngine.Object.Destroy(material);portalEffects?.Dispose();DisposeRoad();DisposeEmpowermentMarks();DisposeDeathEffects();sunspireHexEffect.Dispose();sanctuaryBlessings.Dispose();foreach(var beam in beamViews)beam?.visual.Dispose();if(actorRoot!=null)UnityEngine.Object.Destroy(actorRoot.gameObject);if(arrowMaterial!=null)UnityEngine.Object.Destroy(arrowMaterial);if(cannonMaterial!=null)UnityEngine.Object.Destroy(cannonMaterial);if(runeMaterial!=null)UnityEngine.Object.Destroy(runeMaterial);if(runeWaveMaterial!=null)UnityEngine.Object.Destroy(runeWaveMaterial);if(fangMaterial!=null)UnityEngine.Object.Destroy(fangMaterial);if(sporeMaterial!=null)UnityEngine.Object.Destroy(sporeMaterial);if(blobMaterial!=null)UnityEngine.Object.Destroy(blobMaterial);if(blobMesh!=null)UnityEngine.Object.Destroy(blobMesh);if(arrowMesh!=null)UnityEngine.Object.Destroy(arrowMesh);if(cannonMesh!=null)UnityEngine.Object.Destroy(cannonMesh);if(sawMesh!=null)UnityEngine.Object.Destroy(sawMesh);}
}






public sealed partial class BoardVisual
{
    private sealed class DeathEffect
    {
        public Transform root,stain;
        public Transform[] drops;
        public Vector3[] velocities;
        public float age,size;
    }
    public Action<Vector3,int,bool> GoldEarned;
    private int feedbackBoard=-1,lastKillFeedback;
    private readonly List<DeathEffect> deathEffects=new List<DeathEffect>();
    private readonly Stack<DeathEffect> deathPool=new Stack<DeathEffect>();
    private Material bloodMaterial;
    private Mesh bloodDisc,bloodDrop;
    private void ConsumeKillFeedback(BoardSnapshot snapshot)
    {
        var events=snapshot.killFeedback??Array.Empty<KillFeedback>();
        if(feedbackBoard!=snapshot.board)
        {
            feedbackBoard=snapshot.board;lastKillFeedback=events.Length==0?0:events[events.Length-1].sequence;
            foreach(var effect in deathEffects){effect.root.gameObject.SetActive(false);deathPool.Push(effect);}deathEffects.Clear();return;
        }
        foreach(var item in events)
        {
            if(item.sequence<=lastKillFeedback)continue;lastKillFeedback=item.sequence;
            ShowDeathEffect(item.position,item.size,item.sequence);
            if(item.blastRadius>0)BomberBlastVisual.Show(item.position,Map.transform,item.blastRadius);
            if(item.amount>0)GoldEarned?.Invoke(Map.transform.TransformPoint(item.position),item.amount,item.bossReward);
        }
    }
    private void PrepareBloodMeshes()
    {
        if(bloodMaterial!=null)return;
        bloodMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){name="Stylized blood",color=new Color(.47f,.025f,.055f,.6f)};
        bloodMaterial.SetFloat("_Surface",1);bloodMaterial.SetFloat("_Blend",0);
        bloodMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);bloodMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        bloodMaterial.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);bloodMaterial.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
        bloodMaterial.SetFloat("_ZWrite",0);bloodMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        bloodMaterial.SetOverrideTag("RenderType","Transparent");bloodMaterial.renderQueue=(int)RenderQueue.Transparent;
        bloodMaterial.SetShaderPassEnabled("DepthOnly",false);bloodMaterial.SetShaderPassEnabled("ShadowCaster",false);
        bloodDisc=new Mesh{name="Blood ground splash"};var vertices=new Vector3[17];var indices=new int[48];
        for(int i=0;i<16;i++){float angle=i*Mathf.PI/8;float radius=i%2==0?1f:.62f;vertices[i+1]=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);indices[i*3]=0;indices[i*3+1]=(i+1)%16+1;indices[i*3+2]=i+1;}
        bloodDisc.vertices=vertices;bloodDisc.triangles=indices;bloodDisc.RecalculateNormals();
        bloodDrop=new Mesh{name="Blood droplet"};bloodDrop.vertices=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};bloodDrop.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};bloodDrop.RecalculateNormals();
    }
    private Transform BloodPart(string name,Transform parent,Mesh mesh)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=bloodMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return go.transform;
    }
    private void ShowDeathEffect(Vector3 position,float scale,int seed)
    {
        PrepareBloodMeshes();DeathEffect effect;
        if(deathEffects.Count>=48){effect=deathEffects[0];deathEffects.RemoveAt(0);}
        else if(deathPool.Count>0)effect=deathPool.Pop();
        else
        {
            effect=new DeathEffect{root=new GameObject("Unit death splash").transform,drops=new Transform[6],velocities=new Vector3[6]};effect.root.SetParent(Map.transform,false);
            effect.stain=BloodPart("Temporary blood stain",effect.root,bloodDisc);for(int i=0;i<6;i++)effect.drops[i]=BloodPart("Blood particle",effect.root,bloodDrop);
        }
        effect.root.gameObject.SetActive(true);effect.root.localPosition=position;effect.age=0;effect.size=Mathf.Clamp(Mathf.Sqrt(scale),1,2.5f);
        effect.stain.localPosition=Vector3.up*.028f;effect.stain.localRotation=Quaternion.Euler(0,seed*137.5f,0);effect.stain.localScale=Vector3.one*(.32f*effect.size);
        for(int i=0;i<6;i++)
        {
            float angle=(i*60+seed*23)*Mathf.Deg2Rad;effect.drops[i].gameObject.SetActive(true);effect.drops[i].localPosition=Vector3.up*.18f;effect.drops[i].localScale=Vector3.one*(.035f*effect.size);
            effect.velocities[i]=new Vector3(Mathf.Cos(angle)*.7f,1.1f+(i%3)*.25f,Mathf.Sin(angle)*.7f)*effect.size;
        }
        deathEffects.Add(effect);
    }
    private void UpdateDeathEffects(float dt)
    {
        for(int i=deathEffects.Count-1;i>=0;i--)
        {
            var effect=deathEffects[i];effect.age+=dt;
            for(int n=0;n<6;n++)
            {
                if(!effect.drops[n].gameObject.activeSelf)continue;
                effect.velocities[n]+=Vector3.down*5*dt;effect.drops[n].localPosition+=effect.velocities[n]*dt;
                if(effect.age>.65f||effect.drops[n].localPosition.y<.02f)effect.drops[n].gameObject.SetActive(false);
            }
            effect.stain.localScale=Vector3.one*(.32f*effect.size*Mathf.Clamp01((5-effect.age)/1.2f));
            if(effect.age>=5){effect.root.gameObject.SetActive(false);deathEffects.RemoveAt(i);deathPool.Push(effect);}
        }
    }
    private void DisposeDeathEffects()
    {
        foreach(var effect in deathEffects)if(effect.root!=null)UnityEngine.Object.Destroy(effect.root.gameObject);
        foreach(var effect in deathPool)if(effect.root!=null)UnityEngine.Object.Destroy(effect.root.gameObject);
        if(bloodMaterial!=null)UnityEngine.Object.Destroy(bloodMaterial);if(bloodDisc!=null)UnityEngine.Object.Destroy(bloodDisc);if(bloodDrop!=null)UnityEngine.Object.Destroy(bloodDrop);
    }
}

public sealed partial class BoardVisual
{
    private LineRenderer[] empowermentMarks;
    private Material empowermentMaterial;
    private MaterialPropertyBlock empowermentProperties;
    private float DisplayEmpower(int cell,HexEmpowerment kind)
    {
        if(towerFrame?.empoweredHexes==null||cell<0||cell>=towerFrame.empoweredHexes.Length||towerFrame.empoweredHexes[cell]!=(int)kind)return 0;
        var maze=towerFrame.mazeSettings;return maze==null?0:kind==HexEmpowerment.Power?maze.powerBonus:kind==HexEmpowerment.Reach?maze.reachBonus:maze.hasteBonus;
    }
    private string EmpowermentHint(int cell)
    {
        if(towerFrame?.empoweredHexes==null||towerFrame.empoweredHexes[cell]==0)return "";
        var kind=(HexEmpowerment)towerFrame.empoweredHexes[cell];return "\nEmpowered hex Ãƒâ€šÃ‚Â· "+kind+" +"+Mathf.RoundToInt(DisplayEmpower(cell,kind)*100)+"% Ãƒâ€šÃ‚Â· Only this tower";
    }
    private void UpdateEmpowermentMarks()
    {
        if(empowermentMarks==null)empowermentMarks=new LineRenderer[tiles.Length];
        for(int cell=0;cell<tiles.Length;cell++)
        {
            int kind=towerFrame.empoweredHexes!=null?towerFrame.empoweredHexes[cell]:0;
            if(kind==0){if(empowermentMarks[cell]!=null)empowermentMarks[cell].gameObject.SetActive(false);continue;}
            var line=empowermentMarks[cell];
            if(line==null)
            {
                if(empowermentMaterial==null)empowermentMaterial=new Material(Resources.Load<Material>("GameplayUnlit"));
                var go=new GameObject("Empowered hex "+cell,typeof(LineRenderer));go.transform.SetParent(Map.transform,false);line=go.GetComponent<LineRenderer>();line.sharedMaterial=empowermentMaterial;line.useWorldSpace=false;line.positionCount=6;line.loop=true;line.startWidth=line.endWidth=.07f;line.shadowCastingMode=ShadowCastingMode.Off;empowermentMarks[cell]=line;
                for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;line.SetPosition(i,new Vector3(Mathf.Cos(angle)*.8f,0,Mathf.Sin(angle)*.8f));}
            }
            line.gameObject.SetActive(IsVisible);line.transform.position=tiles[cell].transform.TransformPoint(Vector3.up*(tiles[cell].SurfaceHeight+.04f));
            line.startColor=line.endColor=kind==1?new Color(1,.65f,.18f):kind==2?new Color(.25f,.7f,1):new Color(.35f,1,.6f);
            if(empowermentProperties==null)empowermentProperties=new MaterialPropertyBlock();
            line.GetPropertyBlock(empowermentProperties);empowermentProperties.SetColor("_BaseColor",line.startColor);empowermentProperties.SetColor("_Color",line.startColor);line.SetPropertyBlock(empowermentProperties);
        }
    }
    private void DisposeEmpowermentMarks()
    {
        if(empowermentMarks!=null)foreach(var line in empowermentMarks)if(line!=null)UnityEngine.Object.Destroy(line.gameObject);
        if(empowermentMaterial!=null)UnityEngine.Object.Destroy(empowermentMaterial);
    }
}

public sealed partial class BoardVisual
{
    private GameObject roadRoot;
    private Mesh roadMesh;
    private Material[] roadMaterials;
    private int roadBoard=-1,roadRevision=-1;
    private float roadVergeWidth=.11f;
    private int[] cachedRoadPath;
    private float[] cachedRoadHeights;
    private readonly List<Vector3> roadVertices=new List<Vector3>();
    private readonly List<int>[] roadTriangles={new List<int>(),new List<int>(),new List<int>()};
    private void UpdateRoad(BoardSnapshot snapshot)
    {
#if UNITY_EDITOR
        // Material assets can change without rebuilding the cached road geometry.
        if(roadMaterials!=null)ApplyRoadSurface(Resources.Load<Material>("HexTile/HexRoad"));
#endif
        if(snapshot.enemyRoute==null||snapshot.enemyRoute.Length<2)
        {
            if(roadRoot!=null)roadRoot.SetActive(false);
            if(roadRevision!=-1){ApplyPathDecorations(null);cachedRoadPath=null;cachedRoadHeights=null;roadRevision=-1;}
            return;
        }
        if(roadRoot!=null&&roadBoard==snapshot.board&&roadRevision==snapshot.routeRevision)return;
        // Road geometry lives in map-local coordinates, so it survives camera/board rotation.
        if(roadRoot!=null&&cachedRoadPath!=null&&cachedRoadPath.SequenceEqual(snapshot.enemyRoute)&&cachedRoadHeights.SequenceEqual(snapshot.heights))
        {
            roadBoard=snapshot.board;roadRevision=snapshot.routeRevision;roadRoot.SetActive(IsVisible);return;
        }
        roadBoard=snapshot.board;roadRevision=snapshot.routeRevision;
        cachedRoadPath=(int[])snapshot.enemyRoute.Clone();cachedRoadHeights=(float[])snapshot.heights.Clone();
        ApplyPathDecorations(snapshot.enemyRoute);
        if(roadRoot==null)
        {
            roadRoot=new GameObject("Rerouting dirt road",typeof(MeshFilter),typeof(MeshRenderer));roadRoot.transform.SetParent(Map.transform,false);
            roadRoot.layer=Map.gameObject.layer;
            roadMesh=new Mesh{name="Current enemy road"};roadMesh.MarkDynamic();roadRoot.GetComponent<MeshFilter>().sharedMesh=roadMesh;
            roadMaterials=new[]{SandRoadMaterial("Road sand",new Color(190f/255,137f/255,77f/255)),SandRoadMaterial("Sandy verge",new Color(.54f,.36f,.21f)),SandRoadMaterial("Sand stones",new Color(.79f,.61f,.40f))};
            ApplyRoadSurface(Resources.Load<Material>("HexTile/HexRoad"));
            var renderer=roadRoot.GetComponent<MeshRenderer>();renderer.sharedMaterials=roadMaterials;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        roadRoot.SetActive(IsVisible);roadVertices.Clear();foreach(var triangles in roadTriangles)triangles.Clear();
        var path=snapshot.enemyRoute;var run=new List<Vector3>();
        for(int i=0;i<path.Length;i++)
        {
            int cell=path[i];var centre=RoadCell(cell,snapshot);
            if(tiles[cell].IsRiver)
            {
                // Preserve the existing bridge: road ends at the river bank, not on its planks.
                if(run.Count>0){run.Add(Vector3.Lerp(RoadCell(path[i-1],snapshot),centre,.5f));BuildRoadRun(run);run.Clear();}
                continue;
            }
            if(run.Count==0&&i>0&&tiles[path[i-1]].IsRiver)run.Add(Vector3.Lerp(RoadCell(path[i-1],snapshot),centre,.5f));
            run.Add(centre);
        }
        if(run.Count>0)BuildRoadRun(run);
        roadMesh.Clear();roadMesh.SetVertices(roadVertices);roadMesh.subMeshCount=3;
        for(int i=0;i<3;i++)roadMesh.SetTriangles(roadTriangles[i],i);
        roadMesh.SetUVs(0,roadVertices.Select(v=>new Vector2(v.x,v.z)).ToList());roadMesh.RecalculateNormals();roadMesh.RecalculateTangents();roadMesh.RecalculateBounds();
    }
    // A flat overlay avoids rebuilding and subdividing the terrain beneath the road.
    private Vector3 RoadCell(int cell,BoardSnapshot snapshot)=>Map.transform.InverseTransformPoint(tiles[cell].transform.TransformPoint(Vector3.up*snapshot.heights[cell]))+Vector3.up*.02f;
    private void BuildRoadRun(List<Vector3> cells)
    {
        if(cells.Count<2)return;var points=new List<Vector3>{cells[0]};
        for(int i=1;i<cells.Count-1;i++)
        {
            Vector3 entry=Vector3.Lerp(cells[i-1],cells[i],.7f),exit=Vector3.Lerp(cells[i],cells[i+1],.3f);points.Add(entry);
            for(int step=1;step<=6;step++){float t=step/6f;points.Add((1-t)*(1-t)*entry+2*(1-t)*t*cells[i]+t*t*exit);}
        }
        points.Add(cells[cells.Count-1]);
        var dense=new List<Vector3>{points[0]};
        for(int i=1;i<points.Count;i++)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(points[i-1],points[i])/.12f));
            for(int step=1;step<=steps;step++)dense.Add(Vector3.Lerp(points[i-1],points[i],step/(float)steps));
        }
        points=dense;int start=roadVertices.Count;
        for(int i=0;i<points.Count;i++)
        {
            var forward=i==0?points[1]-points[0]:i==points.Count-1?points[i]-points[i-1]:points[i+1]-points[i-1];forward.y=0;
            Vector3 side=new Vector3(-forward.z,0,forward.x).normalized;
            // Position-based noise stays stable while rebuilding and softens both verges independently.
            float left=.42f+(Mathf.PerlinNoise(points[i].x*1.7f+41,points[i].z*1.7f+13)-.5f)*.14f;
            float right=.42f+(Mathf.PerlinNoise(points[i].x*1.7f+79,points[i].z*1.7f+67)-.5f)*.14f;
            roadVertices.Add(points[i]+side*(left+roadVergeWidth));roadVertices.Add(points[i]+side*left);roadVertices.Add(points[i]-side*right);roadVertices.Add(points[i]-side*(right+roadVergeWidth));
            if(i==0)continue;int previous=start+(i-1)*4,current=start+i*4;
            RoadQuad(previous,current,current+1,previous+1,1);RoadQuad(previous+1,current+1,current+2,previous+2,0);RoadQuad(previous+2,current+2,current+3,previous+3,1);
        }
        // Add stones after every cross-section so strip indexing remains contiguous.
        for(int i=8;i<points.Count;i+=23)
        {
            var centre=points[i]+Vector3.up*.003f;int n=roadVertices.Count;
            roadVertices.Add(centre+new Vector3(-.05f,0,-.025f));roadVertices.Add(centre+new Vector3(-.03f,0,.04f));roadVertices.Add(centre+new Vector3(.05f,0,.025f));roadVertices.Add(centre+new Vector3(.03f,0,-.035f));RoadQuad(n,n+1,n+2,n+3,2);
        }
        RoadCap(points[0]);RoadCap(points[points.Count-1]);
    }
    private void RoadQuad(int a,int b,int c,int d,int material)
    {
        var triangles=roadTriangles[material];triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(a);triangles.Add(c);triangles.Add(d);
    }
    private void RoadCap(Vector3 centre)
    {
        int n=roadVertices.Count;roadVertices.Add(centre);
        for(int i=0;i<20;i++)
        {
            float a=i*Mathf.PI/10;float wobble=(Mathf.PerlinNoise(centre.x+Mathf.Cos(a)*2+31,centre.z+Mathf.Sin(a)*2+17)-.5f)*.07f;
            roadVertices.Add(centre+new Vector3(Mathf.Cos(a)*(.43f+wobble),0,Mathf.Sin(a)*(.43f+wobble)));
            roadVertices.Add(centre+new Vector3(Mathf.Cos(a)*(.43f+roadVergeWidth+wobble),0,Mathf.Sin(a)*(.43f+roadVergeWidth+wobble)));
        }
        for(int i=0;i<20;i++)
        {
            int inner=n+1+i*2,next=n+1+(i+1)%20*2;
            roadTriangles[0].Add(n);roadTriangles[0].Add(next);roadTriangles[0].Add(inner);
            RoadQuad(inner,next,next+1,inner+1,1);
        }
    }
    private Material SandRoadMaterial(string name,Color colour)
    {
        // Use the grass triangle pattern with a separate, visible sand palette.
        var source=Resources.Load<Material>("HexTile/HexRoad")??Resources.Load<Material>("HexTile/HexGrass")??Resources.Load<Material>("GameplayUnlit");
        var material=new Material(source){name=name,color=colour};
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);
        if(material.HasProperty("_LightColor"))material.SetColor("_LightColor",new Color(Mathf.Min(1,colour.r*1.08f),Mathf.Min(1,colour.g*1.08f),Mathf.Min(1,colour.b*1.08f),1));
        // Keep the sampled sand palette separate from the grass material we clone.
        bool roadSurface=name=="Road sand";
        if(material.HasProperty("_UsePalette"))material.SetFloat("_UsePalette",roadSurface?1:0);
        if(roadSurface)
        {
            if(material.HasProperty("_LightColor"))material.SetColor("_LightColor",new Color(184f/255,132f/255,73f/255));
            if(material.HasProperty("_PatchColor3"))material.SetColor("_PatchColor3",new Color(196f/255,143f/255,82f/255));
            if(material.HasProperty("_PatchColor4"))material.SetColor("_PatchColor4",new Color(colour.r*.90f,colour.g*.90f,colour.b*.90f,1));
            if(material.HasProperty("_PatchColor5"))material.SetColor("_PatchColor5",new Color(colour.r*1.08f,colour.g*1.08f,colour.b*1.08f,1));
        }
        if(material.HasProperty("_TerrainType"))material.SetFloat("_TerrainType",0);
        if(material.HasProperty("_RaisedLightness"))material.SetFloat("_RaisedLightness",0);
        if(material.HasProperty("_PatternScale"))material.SetFloat("_PatternScale",(source.HasProperty("_PatternScale")?source.GetFloat("_PatternScale"):1f)*1.6f);
        if(material.HasProperty("_Variation"))material.SetFloat("_Variation",roadSurface?1:.35f);
        if(material.HasProperty("_Color"))material.SetColor("_Color",colour);
        if(material.HasProperty("_BumpScale"))material.SetFloat("_BumpScale",.25f);
        if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.05f);
        material.SetFloat("_Surface",0);material.SetFloat("_ZWrite",1);material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType","Opaque");material.renderQueue=(int)RenderQueue.Geometry;return material;
    }
    private void ApplyPathDecorations(int[] route)
    {
        var occupied=route!=null?new HashSet<int>(route):new HashSet<int>();
        for(int cell=0;cell<tiles.Length;cell++)
            if(tiles[cell]!=null)
                foreach(var decoration in tiles[cell].GetComponentsInChildren<HexDecorations>(true))
                    decoration.ApplyPathOccupancy(occupied.Contains(cell));
    }
    private void DisposeRoad()
    {
        ApplyPathDecorations(null);
        DestroyRoadObject(roadRoot);DestroyRoadObject(roadMesh);
        if(roadMaterials!=null)foreach(var material in roadMaterials)DestroyRoadObject(material);
    }
    private static void DestroyRoadObject(UnityEngine.Object value)
    {
        if(value==null)return;
        if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);
    }
}

/// <summary>Render-only portal energy and capped, reusable arrival/exit particles.</summary>
internal sealed class PortalVisualEffects : IDisposable
{
    private readonly HexMap map;
    private readonly Transform root;
    private readonly Mesh mesh;
    private readonly Material incoming,outgoing,sparks;
    private readonly ParticleSystem particles;
    private Vector3 entry,exit;
    private float nextArrival,nextExit;
    public PortalVisualEffects(HexMap source,BoardSnapshot snapshot=null,HexTile[] tiles=null)
    {
        map=source;var shader=Resources.Load<Shader>("PortalEnergy");if(shader==null)return;
        var obj=new GameObject("Portal effects");obj.transform.SetParent(map.transform,false);root=obj.transform;
        incoming=new Material(shader){name="Incoming portal energy"};incoming.SetColor("_BaseColor",new Color(.12f,.48f,1));
        outgoing=new Material(shader){name="Outgoing portal energy"};outgoing.SetColor("_BaseColor",new Color(1,.36f,.035f));
        sparks=new Material(shader){name="Portal sparks"};sparks.SetColor("_BaseColor",Color.white);sparks.SetFloat("_Spark",1);
        mesh=new Mesh{name="Portal energy surface"};mesh.vertices=new[]{new Vector3(-.6f,0,0),new Vector3(.6f,0,0),new Vector3(.6f,1.8f,0),new Vector3(-.6f,1.8f,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.colors=Enumerable.Repeat(Color.white,4).ToArray();mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();
        if(snapshot?.enemyRoute!=null&&snapshot.enemyRoute.Length>0)
        {
            entry=tiles[snapshot.enemyRoute[0]].transform.localPosition+Vector3.up*tiles[snapshot.enemyRoute[0]].SurfaceHeight;
            int last=snapshot.enemyRoute[snapshot.enemyRoute.Length-1];exit=tiles[last].transform.localPosition+Vector3.up*tiles[last].SurfaceHeight;
        }
        MakeSurface("Incoming portal",incoming,ref entry);MakeSurface("Outgoing portal",outgoing,ref exit);
        var particleObject=new GameObject("Portal arrival and exit sparks",typeof(ParticleSystem));particleObject.transform.SetParent(root,false);particles=particleObject.GetComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.loop=false;main.playOnAwake=false;main.useUnscaledTime=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startLifetime=.4f;main.startSpeed=0;main.startSize=.085f;main.maxParticles=128;
        var emission=particles.emission;emission.enabled=false;var shape=particles.shape;shape.enabled=false;
        var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.5f),new Keyframe(.15f,1),new Keyframe(1,0)));
        var colour=particles.colorOverLifetime;colour.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});colour.color=gradient;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=sparks;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    private void MakeSurface(string name,Material material,ref Vector3 position)
    {
        var anchor=map.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>string.Equals(t.name,name,StringComparison.OrdinalIgnoreCase));
        var surface=new GameObject(name+" energy",typeof(MeshFilter),typeof(MeshRenderer));surface.transform.SetParent(root,false);
        if(anchor!=null)
        {
            surface.transform.position=anchor.TransformPoint(Vector3.up*.12f);surface.transform.rotation=anchor.rotation;
            position=map.transform.InverseTransformPoint(anchor.position);
        }
        else
        {
            surface.transform.localPosition=position+Vector3.up*.12f;
            Vector3 forward=exit-entry;forward.y=0;if(forward.sqrMagnitude>.001f)surface.transform.localRotation=Quaternion.LookRotation(forward);
        }
        surface.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=surface.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    public void SetVisible(bool visible){if(root!=null&&root.gameObject.activeSelf!=visible){root.gameObject.SetActive(visible);if(!visible&&particles!=null)particles.Clear();}}
    public void Tick(){if(root!=null){incoming.SetFloat("_PortalTime",Time.unscaledTime);outgoing.SetFloat("_PortalTime",Time.unscaledTime);}}
    public void Arrival(Vector3 worldPosition)=>Burst(worldPosition,true);
    public void Departure(Vector3 worldPosition)=>Burst(worldPosition,false);
    private void Burst(Vector3 worldPosition,bool arrival)
    {
        if(root==null||!root.gameObject.activeInHierarchy||particles==null)return;
        Vector3 local=map.transform.InverseTransformPoint(worldPosition),anchor=arrival?entry:exit;
        Vector2 difference=new Vector2(local.x-anchor.x,local.z-anchor.z);if(difference.sqrMagnitude>9)return;
        float now=Time.unscaledTime;if(arrival?now<nextArrival:now<nextExit)return;
        if(arrival)nextArrival=now+.05f;else nextExit=now+.05f;
        Color colour=arrival?new Color(.15f,.65f,1):new Color(1,.5f,.08f);
        for(int i=0;i<10;i++)
        {
            float angle=i*Mathf.PI*.2f;Vector3 outward=new Vector3(Mathf.Cos(angle),.6f+i*.04f,Mathf.Sin(angle));
            var emit=new ParticleSystem.EmitParams{position=local+Vector3.up*.45f,velocity=outward*(arrival?1f:.65f),startColor=colour,startSize=.065f+(i%3)*.025f,startLifetime=.25f+(i%4)*.05f};particles.Emit(emit,1);
        }
    }
    public void Dispose()
    {
        if(root!=null)UnityEngine.Object.Destroy(root.gameObject);if(mesh!=null)UnityEngine.Object.Destroy(mesh);
        if(incoming!=null)UnityEngine.Object.Destroy(incoming);if(outgoing!=null)UnityEngine.Object.Destroy(outgoing);if(sparks!=null)UnityEngine.Object.Destroy(sparks);
    }
}

/// <summary>Runtime fallback for maps whose editor-time portal replacement has not run.</summary>
internal static class PortalModelVisual
{
    public static void Install(HexMap map,System.Collections.Generic.List<Material> owned)
    {
        var model=Resources.Load<GameObject>("Portals/StonePortal");if(model==null)return;
        var template=Resources.Load<Material>("GameplayUnlit");if(template==null)return;
        var shared=new System.Collections.Generic.Dictionary<string,Material>();
        foreach(var anchor in map.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Incoming portal"||t.name=="Outgoing portal"))
        {
            if(anchor.Find("Stone portal frame")!=null)continue;
            foreach(Transform child in anchor)child.gameObject.SetActive(false);
            bool incoming=anchor.name=="Incoming portal";var accent=incoming?new Color(.12f,.48f,1):new Color(1,.36f,.035f);
            var frame=UnityEngine.Object.Instantiate(model,anchor,false);frame.name="Stone portal frame";
            var renderers=frame.GetComponentsInChildren<Renderer>(true);
            foreach(var renderer in renderers)
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var source=slots[i];if(source==null)continue;
                    bool tinted=source.name.IndexOf("Portal_Accent",StringComparison.OrdinalIgnoreCase)>=0;
                    string key=source.name+(tinted?(incoming?" blue":" orange"):"");
                    if(!shared.TryGetValue(key,out var material))
                    {
                        material=new Material(template){name=key};
                        var colour=tinted?accent:source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.gray;
                        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);if(material.HasProperty("_Color"))material.SetColor("_Color",colour);
                        if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.12f);
                        if(tinted||source.name.StartsWith("Flame",StringComparison.OrdinalIgnoreCase))
                        {
                            var glow=tinted?accent:source.name.IndexOf("gold",StringComparison.OrdinalIgnoreCase)>=0?new Color(1,.65f,.08f):new Color(1,.2f,.015f);
                            material.EnableKeyword("_EMISSION");if(material.HasProperty("_EmissionColor"))material.SetColor("_EmissionColor",glow*2);
                        }
                        shared.Add(key,material);owned.Add(material);
                    }
                    slots[i]=material;
                }
                renderer.sharedMaterials=slots;
            }
        }
    }
}
