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
public sealed class BoardVisual : IDisposable
{
    private sealed class Actor { public string monsterId;public MonsterPresentation presentation;public GameObject root;public Transform body,projectileAnchor;public Vector3 bodyBase;public float speed,height;public Vector3 start,target;public Quaternion startRotation,rotation;public int hp,maxHp;public Animator animator;public Renderer[] renderers;public ShadowCastingMode[] shadows; }
    private readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
    private readonly Dictionary<string,Stack<Actor>> pools=new Dictionary<string,Stack<Actor>>(StringComparer.Ordinal);
    private readonly Stack<ModularTower>[] towerPools=Enumerable.Range(0,TowerStats.KindCount).Select(_=>new Stack<ModularTower>()).ToArray();
    private readonly ModularTower wildfangPrefab,runekeeperPrefab,cannonPrefab,ballistaPrefab;
    private readonly ModularTower[] progressionPrefabs=new ModularTower[TowerStats.KindCount];
    private readonly TowerProgressionSettings progression;
    private BoardSnapshot towerFrame;
    public bool ShowTowerLabels=true;
    private GUIStyle towerLabelStyle;
    private sealed class Flight { public Transform root;public Vector3 from,to,contactPoint;public Quaternion contactRotation;public float age,duration;public int targetId;public TowerKind kind;public TowerAttack attack;public bool landed; }
    private readonly List<Flight> flights=new List<Flight>();
    private readonly Stack<Flight> arrowPool=new Stack<Flight>();
    private readonly Mesh arrowMesh,cannonMesh;
    private sealed class Impact { public LineRenderer line;public Transform flash;public float age;public Vector3 center; }
    private readonly List<Impact> impacts=new List<Impact>();
    private readonly Stack<Impact> impactPool=new Stack<Impact>();
    private readonly Dictionary<int,int> seenShots=new Dictionary<int,int>();
    private sealed class BeamView { public TowerLaserBeam visual;public int target;public Vector3 from,to;public ModularTower tower;public FloatingCrystal crystal;public bool starter; }
    private readonly BeamView[] beamViews;
    private readonly TowerWeaponView[] weaponViews;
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
    private readonly Material arrowMaterial,cannonMaterial,runeMaterial,fangMaterial,sporeMaterial;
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
        liveFrame.towerDamageBonus=board.TowerDamageBonus;liveFrame.towerSpeedBonus=board.TowerSpeedBonus;liveFrame.traitShards=board.TraitShards;liveFrame.towerLevels=board.TowerLevels;liveFrame.towerShards=board.TowerShards;liveFrame.blessings=board.Blessings;
        liveFrame.traitAffinities=board.TraitAffinities;liveFrame.unlockedAffinities=board.UnlockedAffinities;
        liveFrame.board=player;liveFrame.sequence=sequence;liveFrame.heights=board.Heights;liveFrame.towers=board.Towers;
        if(liveFrame.towerKinds==null)liveFrame.towerKinds=new int[board.TowerKinds.Length];
        for(int i=0;i<board.TowerKinds.Length;i++)liveFrame.towerKinds[i]=(int)board.TowerKinds[i];
        liveFrame.riverStyle=river!=null?(int)river.Style:0;
        Apply(liveFrame,interval,board);
    }
    public HexMap Map { get; }
    public BoardVisual(HexMap map,ModularTower prefab,Scene scene)
    {
        Map=map;towerPrefab=prefab;tiles=map.GetComponentsInChildren<HexTile>().OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        beamViews=new BeamView[tiles.Length];weaponViews=new TowerWeaponView[tiles.Length];sporeViews=new SporebornEffects[tiles.Length];
        wildfangPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/WildfangTower")?.GetComponent<ModularTower>();runekeeperPrefab=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/RunekeeperTower")?.GetComponent<ModularTower>();
        cannonPrefab=Resources.Load<ModularTower>("Towers/CannonTower");ballistaPrefab=Resources.Load<ModularTower>("Towers/BallistaTower");
        progression=TowerProgressionAsset.Load().CreateSettings();foreach(var form in progression.forms)progressionPrefabs[(int)form.kind]=ValleyTD.Towers.TowerProgressionAsset.LoadPrefab(form.prefabResource)?.GetComponent<ModularTower>();
        river=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>(true)).FirstOrDefault();
        var root=new GameObject("Board Visual Actors");SceneManager.MoveGameObjectToScene(root,scene);actorRoot=root.transform;
        monsters=Resources.Load<HexMonsterPool>("HexMonsters");
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(catalog==null)throw new InvalidOperationException("Monster catalog is missing.");
        foreach(var entry in catalog.Entries){creaturePrefabs.Add(entry.Id,entry.Prefab);creatureLooks.Add(entry.Id,entry.CreatePresentation());}
        arrowMaterial=new Material(Resources.Load<Material>("GameplayUnlit"));arrowMaterial.color=new Color(1f,.73f,.28f);cannonMaterial=new Material(arrowMaterial){color=new Color(.2f,.23f,.26f)};runeMaterial=new Material(arrowMaterial){color=new Color(.2f,.65f,1)};fangMaterial=new Material(arrowMaterial){color=new Color(.45f,.85f,.25f)};sporeMaterial=new Material(arrowMaterial){color=new Color(.68f,.28f,.76f)};arrowMesh=CreateArrowMesh();
        cannonMesh=new Mesh{name="Shared cannonball"};cannonMesh.vertices=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};cannonMesh.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};cannonMesh.RecalculateNormals();cannonMesh.RecalculateBounds();
        var shader=Resources.Load<Shader>("MinionBlobShadow");
        if(shader!=null)
        {
            blobMaterial=new Material(shader){enableInstancing=true};
            blobMesh=new Mesh{name="Shared minion shadow quad"};
            blobMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            blobMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};blobMesh.triangles=new[]{0,1,2,0,2,3};blobMesh.RecalculateBounds();
        }
    }
    public void Apply(BoardSnapshot snapshot,float interval=.2f,BoardSimulation live=null)
    {
        if(snapshot==null||snapshot.heights.Length!=tiles.Length)return;
        if(snapshot.board!=lastBoard)
        {
            foreach(var impact in impacts){impact.line.gameObject.SetActive(false);impactPool.Push(impact);}impacts.Clear();
            foreach(var actor in actors.Values)Release(actor);actors.Clear();lastSequence=0;lastBoard=snapshot.board;
            foreach(var flight in flights){flight.root.gameObject.SetActive(false);arrowPool.Push(flight);}flights.Clear();
            if (projectileRoot != null)
            {
                projectileRoot.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(projectileRoot.gameObject);
                projectileRoot = null;
            }
        }
        if(snapshot.sequence<=lastSequence)return;lastSequence=snapshot.sequence;towerFrame=snapshot;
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
                int oldKind=(int)TowerIdentity.Read(tower);tower.gameObject.SetActive(false);tower.transform.SetParent(actorRoot,false);towerPools[oldKind].Push(tower);tower=null;occupancyChanged=true;
            }
            if(snapshot.towers[i]&&tower==null)
            {
                if(kind<0||kind>=towerPools.Length)continue;
                var pool=towerPools[kind];var prefab=progressionPrefabs[kind]!=null?progressionPrefabs[kind]:kind==4?ballistaPrefab:kind==3?cannonPrefab:kind==2?runekeeperPrefab:kind==1?wildfangPrefab:towerPrefab;
                if(prefab==null)continue;
                if(pool.Count>0){tower=pool.Pop();tower.transform.SetParent(tile.TowerSlot.transform,false);tower.transform.localPosition=Vector3.zero;tower.gameObject.SetActive(true);}
                else{tower=UnityEngine.Object.Instantiate(prefab,tile.TowerSlot.transform,false);foreach(var behaviour in tower.GetComponentsInChildren<MonoBehaviour>(true))if(!(behaviour is FloatingCrystal)&&!(behaviour is SporebornEffects)&&!(behaviour is TowerIdleMotion))behaviour.enabled=false;}
                occupancyChanged=true;
            }
            if(occupancyChanged)tile.RefreshOccupancy();
            sporeViews[i]=tower!=null?tower.GetComponent<SporebornEffects>():null;
            weaponViews[i]=tower!=null?tower.GetComponent<TowerWeaponView>():null;
            if (tower != null && tower.ProjectilePreset != null) projectileCells.Add(i);
        }
        if(river!=null)river.SetStyle((RiverCrossingStyle.CrossingStyle)snapshot.riverStyle);
        alive.Clear();
        int count=live!=null?live.Minions.Count:snapshot.orcs.Length;
        for(int enemyIndex=0;enemyIndex<count;enemyIndex++)
        {
            var enemy=live==null?snapshot.orcs[enemyIndex]:null;
            var minion=live!=null?live.Minions[enemyIndex]:null;
            int id=live!=null?minion.id:enemy.id,hp=live!=null?minion.hp:enemy.hp;
            string monsterId=live!=null?minion.monsterId:enemy.monsterId;
            float yaw=live!=null?minion.yaw:enemy.yaw;
            alive.Add(id);Vector3 target=Map.transform.position+(live!=null?minion.position:enemy.p);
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
                    foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
                    // The authored match map used a 0.33m base unit height.
                    float offset=MonsterVisualPreparation.Prepare(body,!look.preserveMaterials&&monsters!=null?monsters.PaletteMaterial:null,.33f,look.heightScale);
                    body.transform.localPosition+=Vector3.up*offset;
                    var animator=root.GetComponentInChildren<Animator>();if(animator!=null&&animator.runtimeAnimatorController==null)animator=null;
                    if(animator!=null){animator.applyRootMotion=false;animator.speed=.8667f;animator.cullingMode=AnimatorCullingMode.CullCompletely;}
                    var renderers=root.GetComponentsInChildren<Renderer>(true);
                    actor=new Actor{monsterId=monsterId,presentation=look,root=root,body=body.transform,bodyBase=body.transform.localPosition,animator=animator,renderers=renderers,shadows=renderers.Select(r=>r.shadowCastingMode).ToArray()};
                }
                actor.height=actor.renderers.Length>0?actor.renderers.Max(r=>r.bounds.max.y)-actor.root.transform.position.y:.63f;
                actor.root.transform.position=target;actor.root.transform.rotation=Quaternion.Euler(0,yaw,0);actors.Add(id,actor);
            }
            actor.start=actor.root.transform.position;actor.startRotation=actor.root.transform.rotation;
            actor.target=target;actor.rotation=Quaternion.Euler(0,yaw,0);actor.hp=hp;actor.maxHp=live!=null?minion.maxHp:enemy.maxHp;
            actor.speed=live!=null?minion.MovementSpeed:enemy.speed;
            if(actor.animator!=null)actor.animator.speed=actor.presentation.animationSpeed*actor.speed/actor.presentation.animationReferenceSpeed;
        }
        removed.Clear();foreach(int id in actors.Keys)if(!alive.Contains(id))removed.Add(id);
        foreach(int id in removed){var actor=actors[id];Release(actor);actors.Remove(id);}
        for(int cell=0;cell<weaponViews.Length;cell++)if(weaponViews[cell]!=null)
        {
            var origin=tiles[cell].transform.position;Actor nearest=null;
            float range=progression.Find((TowerKind)snapshot.towerKinds[cell])?.range??TowerStats.Range((TowerKind)snapshot.towerKinds[cell]),distance=range*range;
            foreach(var actor in actors.Values){var delta=actor.target-origin;float square=delta.x*delta.x+delta.z*delta.z;if(square<=distance){nearest=actor;distance=square;}}
            if(nearest!=null)weaponViews[cell].Aim(nearest.target+Vector3.up*.3f);
        }
        int shots=live!=null?live.Shots.Count:snapshot.shots?.Length??0;
        seenShots.TryGetValue(snapshot.board,out int seen);int newest=seen;
        for(int i=0;i<shots;i++)
        {
            int id=live!=null?live.Shots[i].id:snapshot.shots[i].id;
            if(id<=seen)continue;newest=Math.Max(newest,id);
            Vector3 from=live!=null?live.Shots[i].from:snapshot.shots[i].from,end=live!=null?live.Shots[i].to:snapshot.shots[i].to;
            var kind=(TowerKind)(live!=null?(int)live.Shots[i].kind:snapshot.shots[i].kind);
            Vector3 worldFrom = Map.transform.position + from;
            Vector3 worldEnd = Map.transform.position + end;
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
                for(int cell=0;cell<sporeViews.Length;cell++)if(sporeViews[cell]!=null){var delta=tiles[cell].transform.position-(Map.transform.position+from);float square=delta.x*delta.x+delta.z*delta.z;if(square<nearest){nearest=square;source=cell;}}
                if(source>=0)
                {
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
        Transform contact = null;
        Vector3 normal = Vector3.zero;
        if (preset.groundImpact) to.y = groundHeight;
        else if (actors.TryGetValue(targetId, out var actor))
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
        if(beam.tower!=tower){beam.tower=tower;beam.crystal=tower!=null?tower.GetComponent<FloatingCrystal>():null;}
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
        if(aiming!=null&&aiming.TryGetComponent<TowerWeaponView>(out var weapon))weapon.Aim(to);
        flight.root.GetComponent<MeshFilter>().sharedMesh=(progression.Find(kind)?.attack==TowerAttack.Splash||kind==TowerKind.Cannon)?cannonMesh:arrowMesh;flight.root.localScale=Vector3.one*((progression.Find(kind)?.attack==TowerAttack.Splash||kind==TowerKind.Cannon)?.12f:kind==TowerKind.Ballista||kind==TowerKind.SunArbalest?1.5f:1f);flight.root.GetComponent<MeshRenderer>().sharedMaterial=kind==TowerKind.Cannon?cannonMaterial:progression.Find(kind)?.trait==3?sporeMaterial:progression.Find(kind)?.trait==2?runeMaterial:progression.Find(kind)?.trait==1?fangMaterial:arrowMaterial;
        flight.root.position=from;flight.root.rotation=Quaternion.LookRotation((to-from).sqrMagnitude>.00001f?to-from:Vector3.forward);
        flights.Add(flight);
    }
    private void ShowImpact(Vector3 center,float radius=TowerStats.SplashRadius,TowerKind kind=TowerKind.Cannon)
    {
        Impact impact;if(impactPool.Count>0){impact=impactPool.Pop();impact.line.gameObject.SetActive(true);}else{var go=new GameObject("Cannon blast radius");go.transform.SetParent(actorRoot,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=arrowMaterial;line.loop=true;line.positionCount=40;line.useWorldSpace=true;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;var flash=new GameObject("Blast flash",typeof(MeshFilter),typeof(MeshRenderer));flash.transform.SetParent(go.transform,false);flash.GetComponent<MeshFilter>().sharedMesh=cannonMesh;flash.GetComponent<MeshRenderer>().sharedMaterial=arrowMaterial;flash.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;impact=new Impact{line=line,flash=flash.transform};}
        var material=progression.Find(kind)?.trait==3?sporeMaterial:progression.Find(kind)?.trait==2?runeMaterial:progression.Find(kind)?.trait==1?fangMaterial:arrowMaterial;impact.line.sharedMaterial=material;impact.flash.GetComponent<MeshRenderer>().sharedMaterial=material;
        impact.age=0;impact.center=center;impact.flash.position=center;impact.flash.localScale=Vector3.one*.6f;impact.line.startWidth=impact.line.endWidth=.085f;
        for(int i=0;i<40;i++){float angle=i*Mathf.PI*2/40;impact.line.SetPosition(i,center+new Vector3(Mathf.Sin(angle)*radius,-.26f,Mathf.Cos(angle)*radius));}impacts.Add(impact);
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
    public void Update(float dt,Camera camera=null)
    {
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
            if (!flight.landed && victim != null) flight.to=ContactPoint(victim,flight.from,out _);
            float progress=Mathf.Clamp01(flight.age/flight.duration);
            float arc=flight.kind==TowerKind.Cannon?.65f:flight.attack==TowerAttack.Pierce?0:.25f;
            Vector3 point=Vector3.Lerp(flight.from,flight.to,progress)+Vector3.up*(Mathf.Sin(progress*Mathf.PI)*arc);
            Vector3 tangent=flight.to-flight.from+Vector3.up*(Mathf.Cos(progress*Mathf.PI)*Mathf.PI*arc);
            flight.root.position=point;if(tangent.sqrMagnitude>.00001f)flight.root.rotation=Quaternion.LookRotation(tangent);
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
        for(int i=impacts.Count-1;i>=0;i--){var impact=impacts[i];impact.age+=dt;float fade=impact.age/.4f;impact.flash.localScale=Vector3.one*(.6f*Mathf.Max(0,1-fade));impact.line.startWidth=impact.line.endWidth=.085f*(1-fade);if(fade>=1){impact.line.gameObject.SetActive(false);impactPool.Push(impact);impacts.RemoveAt(i);}}
        blendTime+=dt;float factor=Mathf.Clamp01(blendTime/blendDuration);
        foreach(var actor in actors.Values)
        {
            actor.root.transform.position=Vector3.Lerp(actor.start,actor.target,factor);actor.root.transform.rotation=Quaternion.RotateTowards(actor.root.transform.rotation,actor.rotation,160f*dt);
            if(actor.animator==null)actor.body.localPosition=actor.bodyBase+Vector3.up*(Mathf.Abs(Mathf.Sin(Time.unscaledTime*actor.speed*9f))* .04f);
        }
        foreach(var beam in beamViews)if(beam!=null)
        {
            if(beam.target<=0){beam.visual.Hide();continue;}
            Vector3 from=beam.crystal!=null&&beam.crystal.Crystal!=null?beam.crystal.Crystal.position:Map.transform.position+beam.from;
            Vector3 to=actors.TryGetValue(beam.target,out var actor)?ContactPoint(actor,from,out _):Map.transform.position+beam.to;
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
        int hovered=-1;float nearest=float.PositiveInfinity;
        bool overUI=UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        if(!overUI)
        {
            foreach(var hit in Physics.RaycastAll(camera.ScreenPointToRay(TowerPresentation.Pointer),1000))
            {
                var tower=hit.collider.GetComponentInParent<ModularTower>();if(tower==null||hit.distance>=nearest)continue;
                var tile=tower.GetComponentInParent<HexTile>();int cell=Array.IndexOf(tiles,tile);
                if(cell>=0&&towerFrame.towers[cell]){hovered=cell;nearest=hit.distance;}
            }
        }
        if (hovered < 0) return;
        if (towerTooltip != null)
        {
            TowerPresentation.DrawTooltip(towerTooltip(hovered));
            return;
        }
        var kind=(TowerKind)towerFrame.towerKinds[hovered];
        TowerPresentation.DrawTooltip(TowerPresentation.Details(kind,progression,towerFrame.towerLevels?[hovered]??1,towerFrame.towerShards?[hovered]??0,towerFrame.blessings?[hovered]??0,damageBonus:towerFrame.towerDamageBonus?[hovered]??0,speedBonus:towerFrame.towerSpeedBonus?[hovered]??0));
    }
    private static void DrawShard(Vector2 center,bool filled,Color trait)
    {
        var matrix=GUI.matrix;var colour=GUI.color;
        GUIUtility.RotateAroundPivot(45,center);GUI.color=new Color(.75f,.82f,.9f);GUI.DrawTexture(new Rect(center.x-5,center.y-5,10,10),Texture2D.whiteTexture);
        GUI.color=filled?trait:new Color(.07f,.1f,.15f);GUI.DrawTexture(new Rect(center.x-3.5f,center.y-3.5f,7,7),Texture2D.whiteTexture);
        GUI.matrix=matrix;GUI.color=colour;
    }
    public void Dispose(){foreach(var beam in beamViews)beam?.visual.Dispose();if(actorRoot!=null)UnityEngine.Object.Destroy(actorRoot.gameObject);if(arrowMaterial!=null)UnityEngine.Object.Destroy(arrowMaterial);if(cannonMaterial!=null)UnityEngine.Object.Destroy(cannonMaterial);if(runeMaterial!=null)UnityEngine.Object.Destroy(runeMaterial);if(fangMaterial!=null)UnityEngine.Object.Destroy(fangMaterial);if(sporeMaterial!=null)UnityEngine.Object.Destroy(sporeMaterial);if(blobMaterial!=null)UnityEngine.Object.Destroy(blobMaterial);if(blobMesh!=null)UnityEngine.Object.Destroy(blobMesh);if(arrowMesh!=null)UnityEngine.Object.Destroy(arrowMesh);if(cannonMesh!=null)UnityEngine.Object.Destroy(cannonMesh);}
}





