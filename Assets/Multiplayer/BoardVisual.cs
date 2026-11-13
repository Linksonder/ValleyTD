using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using ValleyTD.Match;

/// <summary>Presentation only: no health components, target selection or gameplay coroutines.</summary>
public sealed class BoardVisual : IDisposable
{
    private sealed class Actor { public GameObject root;public Vector3 start,target;public Quaternion startRotation,rotation;public int hp,maxHp;public Animator animator;public Renderer[] renderers;public ShadowCastingMode[] shadows; }
    private readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
    private readonly Stack<Actor> pool=new Stack<Actor>();
    private readonly Stack<ModularTower>[] towerPools={new Stack<ModularTower>(),new Stack<ModularTower>(),new Stack<ModularTower>()};
    private readonly ModularTower wildfangPrefab,runekeeperPrefab;
    private sealed class Flight { public Transform root;public Vector3 from,to;public float age,duration; }
    private readonly List<Flight> flights=new List<Flight>();
    private readonly Stack<Flight> arrowPool=new Stack<Flight>();
    private readonly Mesh arrowMesh;
    private readonly Dictionary<int,int> seenShots=new Dictionary<int,int>();
    private sealed class BeamView { public TowerLaserBeam visual;public int target;public Vector3 from,to;public ModularTower tower;public FloatingCrystal crystal; }
    private readonly BeamView[] beamViews;
    private readonly Transform actorRoot;
    private readonly HexTile[] tiles;
    private readonly HexEnemyRoute normalizer;
    private readonly ModularTower towerPrefab;
    private readonly GameObject[] models;
    private readonly HexMonsterPool monsters;
    private readonly Material arrowMaterial;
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
    public void ApplyLive(BoardSimulation board,int player,int sequence,float interval)
    {
        liveFrame.board=player;liveFrame.sequence=sequence;liveFrame.heights=board.Heights;liveFrame.towers=board.Towers;
        if(liveFrame.towerKinds==null)liveFrame.towerKinds=new int[board.TowerKinds.Length];
        for(int i=0;i<board.TowerKinds.Length;i++)liveFrame.towerKinds[i]=(int)board.TowerKinds[i];
        liveFrame.riverStyle=river!=null?(int)river.Style:0;
        Apply(liveFrame,interval,board);
    }
    public HexMap Map { get; }
    public BoardVisual(HexMap map,HexEnemyRoute route,ModularTower prefab,Scene scene)
    {
        Map=map;normalizer=route;towerPrefab=prefab;tiles=map.GetComponentsInChildren<HexTile>().OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        beamViews=new BeamView[tiles.Length];
        wildfangPrefab=Resources.Load<ModularTower>("Towers/WildfangTower");runekeeperPrefab=Resources.Load<ModularTower>("Towers/RunekeeperTower");
        river=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>(true)).FirstOrDefault();
        var root=new GameObject("Board Visual Actors");SceneManager.MoveGameObjectToScene(root,scene);actorRoot=root.transform;
        monsters=Resources.Load<HexMonsterPool>("HexMonsters");models=monsters!=null?monsters.GetSpawnChoices():Array.Empty<GameObject>();
        arrowMaterial=new Material(Resources.Load<Material>("GameplayUnlit"));arrowMaterial.color=new Color(1f,.73f,.28f);arrowMesh=CreateArrowMesh();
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
            foreach(var actor in actors.Values){actor.root.SetActive(false);pool.Push(actor);}actors.Clear();lastSequence=0;lastBoard=snapshot.board;
            foreach(var flight in flights){flight.root.gameObject.SetActive(false);arrowPool.Push(flight);}flights.Clear();
        }
        if(snapshot.sequence<=lastSequence)return;lastSequence=snapshot.sequence;
        blendTime=0;blendDuration=Mathf.Max(.001f,interval);
        for(int i=0;i<tiles.Length;i++)
        {
            var tile=tiles[i];if(!Mathf.Approximately(tile.SurfaceHeight,snapshot.heights[i]))tile.ApplyViewHeight(snapshot.heights[i]);
            var tower=tile.TowerSlot.Tower;
            int kind=snapshot.towerKinds!=null?snapshot.towerKinds[i]:0;
            if(tower!=null&&(!snapshot.towers[i]||(int)TowerIdentity.Read(tower)!=kind))
            {
                int oldKind=(int)TowerIdentity.Read(tower);tower.gameObject.SetActive(false);tower.transform.SetParent(actorRoot,false);towerPools[oldKind].Push(tower);tower=null;
            }
            if(snapshot.towers[i]&&tower==null)
            {
                var pool=towerPools[kind];var prefab=kind==2?runekeeperPrefab:kind==1?wildfangPrefab:towerPrefab;
                if(prefab==null)continue;
                if(pool.Count>0){tower=pool.Pop();tower.transform.SetParent(tile.TowerSlot.transform,false);tower.transform.localPosition=Vector3.zero;tower.gameObject.SetActive(true);}
                else{tower=UnityEngine.Object.Instantiate(prefab,tile.TowerSlot.transform,false);foreach(var behaviour in tower.GetComponentsInChildren<MonoBehaviour>(true))if(!(behaviour is FloatingCrystal))behaviour.enabled=false;}
            }
        }
        if(river!=null)river.SetStyle((RiverCrossingStyle.CrossingStyle)snapshot.riverStyle);
        alive.Clear();
        int count=live!=null?live.Minions.Count:snapshot.orcs.Length;
        for(int enemyIndex=0;enemyIndex<count;enemyIndex++)
        {
            var enemy=live==null?snapshot.orcs[enemyIndex]:null;
            var minion=live!=null?live.Minions[enemyIndex]:null;
            int id=live!=null?minion.id:enemy.id,hp=live!=null?minion.hp:enemy.hp;
            float yaw=live!=null?minion.yaw:enemy.yaw;
            alive.Add(id);Vector3 target=Map.transform.position+(live!=null?minion.position:enemy.p);
            if(!actors.TryGetValue(id,out var actor))
            {
                if(pool.Count>0){actor=pool.Pop();actor.root.SetActive(true);}
                else
                {
                    if(models.Length==0)continue;var root=UnityEngine.Object.Instantiate(models[live!=null?0:Mathf.Min(enemy.model,models.Length-1)],target,Quaternion.identity,actorRoot);
                    foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
                    if(normalizer!=null)normalizer.PrepareMonster(root,monsters.PaletteMaterial);
                    var animator=root.GetComponentInChildren<Animator>();if(animator!=null){animator.applyRootMotion=false;animator.speed=.8667f;animator.cullingMode=AnimatorCullingMode.CullCompletely;}
                    var renderers=root.GetComponentsInChildren<Renderer>(true);
                    actor=new Actor{root=root,animator=animator,renderers=renderers,shadows=renderers.Select(r=>r.shadowCastingMode).ToArray()};
                }
                actor.root.transform.position=target;actor.root.transform.rotation=Quaternion.Euler(0,yaw,0);actors.Add(id,actor);
            }
            actor.start=actor.root.transform.position;actor.startRotation=actor.root.transform.rotation;
            actor.target=target;actor.rotation=Quaternion.Euler(0,yaw,0);actor.hp=hp;actor.maxHp=live!=null?minion.maxHp:enemy.maxHp;
            if(actor.animator!=null)actor.animator.speed=.8667f*(live!=null?minion.speed:enemy.speed)/.9f;
        }
        removed.Clear();foreach(int id in actors.Keys)if(!alive.Contains(id))removed.Add(id);
        foreach(int id in removed){var actor=actors[id];actor.root.SetActive(false);pool.Push(actor);actors.Remove(id);}
        int shots=live!=null?live.Shots.Count:snapshot.shots?.Length??0;
        seenShots.TryGetValue(snapshot.board,out int seen);int newest=seen;
        for(int i=0;i<shots;i++)
        {
            int id=live!=null?live.Shots[i].id:snapshot.shots[i].id;
            if(id<=seen)continue;newest=Math.Max(newest,id);
            Vector3 from=live!=null?live.Shots[i].from:snapshot.shots[i].from,end=live!=null?live.Shots[i].to:snapshot.shots[i].to;
            LaunchArrow(Map.transform.position+from,Map.transform.position+end);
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
    private void SetBeam(int cell,int target,Vector3 from,Vector3 to)
    {
        if(cell<0||cell>=beamViews.Length)return;
        var beam=beamViews[cell];if(beam==null)beamViews[cell]=beam=new BeamView{visual=new TowerLaserBeam(actorRoot)};
        beam.target=target;beam.from=from;beam.to=to;
        var tower=tiles[cell].TowerSlot.Tower;
        if(beam.tower!=tower){beam.tower=tower;beam.crystal=tower!=null?tower.GetComponent<FloatingCrystal>():null;}
    }
    private void LaunchArrow(Vector3 from,Vector3 to)
    {
        Flight flight;
        if(arrowPool.Count>0){flight=arrowPool.Pop();flight.root.gameObject.SetActive(true);}
        else
        {
            var root=new GameObject("Flying arrow",typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(actorRoot,false);
            root.GetComponent<MeshFilter>().sharedMesh=arrowMesh;var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=arrowMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;flight=new Flight{root=root.transform};
        }
        flight.from=from;flight.to=to;flight.age=0;flight.duration=Mathf.Clamp(Vector3.Distance(from,to)/12f,.18f,.5f);
        flight.root.GetComponent<MeshFilter>().sharedMesh=arrowMesh;flight.root.GetComponent<MeshRenderer>().sharedMaterial=arrowMaterial;
        flight.root.position=from;flight.root.rotation=Quaternion.LookRotation((to-from).sqrMagnitude>.00001f?to-from:Vector3.forward);
        flights.Add(flight);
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
        for(int i=flights.Count-1;i>=0;i--)
        {
            var flight=flights[i];flight.age+=dt;float progress=Mathf.Clamp01(flight.age/flight.duration);
            Vector3 point=Vector3.Lerp(flight.from,flight.to,progress)+Vector3.up*(Mathf.Sin(progress*Mathf.PI)*.25f);
            Vector3 tangent=flight.to-flight.from+Vector3.up*(Mathf.Cos(progress*Mathf.PI)*Mathf.PI*.25f);
            flight.root.position=point;if(tangent.sqrMagnitude>.00001f)flight.root.rotation=Quaternion.LookRotation(tangent);
            if(progress>=1){flight.root.gameObject.SetActive(false);arrowPool.Push(flight);flights.RemoveAt(i);}
        }
        blendTime+=dt;float factor=Mathf.Clamp01(blendTime/blendDuration);
        foreach(var actor in actors.Values){actor.root.transform.position=Vector3.Lerp(actor.start,actor.target,factor);actor.root.transform.rotation=Quaternion.Slerp(actor.startRotation,actor.rotation,factor);}
        foreach(var beam in beamViews)if(beam!=null)
        {
            if(beam.target<=0){beam.visual.Hide();continue;}
            Vector3 from=beam.crystal!=null&&beam.crystal.Crystal!=null?beam.crystal.Crystal.position:Map.transform.position+beam.from;
            Vector3 to=actors.TryGetValue(beam.target,out var actor)?actor.root.transform.position+Vector3.up*.3f:Map.transform.position+beam.to;
            beam.visual.Show(from,to);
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
    public void DrawBars(Camera camera)
    {
        if(Event.current.type!=EventType.Repaint)return;
        var colour=GUI.color;
        foreach(var actor in actors.Values)
        {
            if(actor.hp>=actor.maxHp)continue;Vector3 screen=camera.WorldToScreenPoint(actor.root.transform.position+Vector3.up*.75f);if(screen.z<=0)continue;
            var rect=new Rect(screen.x-18,Screen.height-screen.y,36,4);GUI.color=Color.black;GUI.DrawTexture(rect,Texture2D.whiteTexture);rect.width*=actor.hp/(float)Mathf.Max(1,actor.maxHp);GUI.color=new Color(.3f,.9f,.25f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }
        GUI.color=colour;
    }
    public void Dispose(){foreach(var beam in beamViews)beam?.visual.Dispose();if(actorRoot!=null)UnityEngine.Object.Destroy(actorRoot.gameObject);if(arrowMaterial!=null)UnityEngine.Object.Destroy(arrowMaterial);if(blobMaterial!=null)UnityEngine.Object.Destroy(blobMaterial);if(blobMesh!=null)UnityEngine.Object.Destroy(blobMesh);if(arrowMesh!=null)UnityEngine.Object.Destroy(arrowMesh);}
}





