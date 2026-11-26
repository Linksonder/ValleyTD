// Copy to isolated Assets/Editor; run -executeMethod CreatureChecks.Start without -quit.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Monsters;

public static class CreatureChecks
{
    private const string Active="ValleyTD.CreatureChecks.Active";
    private static int stage;
    private static double deadline;
    private static MatchSession session;
    public static void Start()
    {
        SessionState.SetBool(Active,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");Register();EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] private static void Register()
    {
        if(!SessionState.GetBool(Active,false))return;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
    }
    private static void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)Fail(message);}
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static void Fail(string message){SessionState.SetBool(Active,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;Debug.LogError("CREATURE_SMOKE_FAILED "+message);EditorApplication.Exit(1);}
    private static void CheckActors()
    {
        var root=GameObject.Find("Board Visual Actors");Require(root!=null,"Missing actor root");
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        var route=UnityEngine.Object.FindFirstObjectByType<HexEnemyRoute>(FindObjectsInactive.Include);
        float height=new SerializedObject(route).FindProperty("monsterHeight").floatValue;
        foreach(Transform actor in root.transform)
        {
            if(!actor.gameObject.activeSelf||!actor.name.StartsWith("Minion "))continue;
            string id=actor.name.Substring(7);catalog.TryGetPrefab(id,out var prefab);catalog.TryGetPresentation(id,out var look);
            var body=actor.GetChild(0);Require(body.name==prefab.name+"(Clone)","Wrong pooled visual: "+id);
            var renderers=body.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Require(Mathf.Abs(bounds.size.y-height*look.heightScale)<height*look.heightScale*.5f,"Unexpected height: "+id+" "+bounds.size.y);
            Require(Mathf.Abs(bounds.min.y-actor.position.y)<.2f,"Ground offset: "+id+" "+(bounds.min.y-actor.position.y));
            if(look.preserveMaterials)Require(renderers.SelectMany(r=>r.sharedMaterials).All(m=>m.shader.name.StartsWith("Universal Render Pipeline/")),"Material replaced: "+id);
        }
    }
    private static void CheckSnapshots(MatchRuntime runtime)
    {
        var copy=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(runtime.GetBoard(0)));Require(copy.IsValid(),"Invalid snapshot");
        Require(copy.orcs.Select(m=>m.monsterId).Distinct().Count()==16,"Snapshot did not contain all creatures");
        var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(runtime.View);
        copy.board=1;copy.sequence=runtime.Sequence+100;visual.Apply(copy,.05f);CheckActors();
        var ids=runtime.Catalog.CreateRuntimeCatalog().Ids;
        for(int i=0;i<copy.orcs.Length;i++)copy.orcs[i].monsterId=ids[(i+1)%ids.Length];
        copy.sequence++;visual.Apply(copy,.05f);CheckActors();
        var units=copy.orcs;copy.orcs=Array.Empty<BoardSnapshot.Orc>();copy.sequence++;visual.Apply(copy,.05f);
        Require(visual.ActorCount==0,"Actors not released");copy.orcs=units;copy.sequence++;visual.Apply(copy,.05f);CheckActors();
    }
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(deadline==0)deadline=EditorApplication.timeSinceStartup+90;
        if(EditorApplication.timeSinceStartup>deadline){Fail("Timeout at stage "+stage);return;}
        try
        {
            if(session==null)session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();if(session==null)return;
            if(stage==0)
            {
                if(session.Runtime?.Engine==null)return;
                var board=session.Runtime.Engine.Boards[0];Array.Clear(board.Towers,0,board.Towers.Length);
                var path=new System.Collections.Generic.List<int>();int cell=board.Definition.Spawn;
                while(cell!=board.Definition.Goal){path.Add(cell);cell=board.Definition.Neighbours[cell].First(n=>board.Distances[n]>=0&&board.Distances[n]<board.Distances[cell]);}
                var ids=session.Runtime.Catalog.CreateRuntimeCatalog().Ids;
                for(int i=0;i<ids.Length;i++)
                {
                    board.Spawn(100000+i,-1,1,ids[i],1);var m=board.Minions.Last();m.cell=path[i%path.Count];m.next=-1;m.position=board.Definition.Ground(m.cell);
                }
                stage=1;
            }
            else if(stage==1)
            {
                if(session.Runtime.View.VisibleMonsterTypes.Length<16)return;
                CheckActors();CheckSnapshots(session.Runtime);Debug.Log("CREATURE_SMOKE_ALL_16_OK live,snapshot,pool,scale,ground,materials");
                session.ReturnToMenu();stage=2;
            }
            else if(stage==2)
            {
                if(session.Phase!=MatchSession.SessionPhase.Menu)return;
                session.Rules.buildSeconds=.2f;session.Rules.rotationSeconds=.1f;session.Rules.combatSeconds=3;session.Rules.restSeconds=.5f;
                session.Rules.tickSeconds=.05f;session.Rules.startingLives=1000;
                Require(session.StartSimulation(3),"Local multiplayer did not start");stage=3;
            }
            else if(stage==3)
            {
                if(session.Runtime?.View==null||session.Runtime.View.VisibleMonsterTypes.Length<2)return;
                CheckActors();Require(PortalRingPlanner.IsSingleRing(session.Runtime.Engine.Targets),"Invalid ring");
                Require(session.Runtime.View.ViewPlayer(1),"Board switch failed");stage=4;
            }
            else if(stage==4)
            {
                if(session.Runtime.View.VisibleMonsterTypes.Length<2)return;
                CheckActors();SessionState.SetBool(Active,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
                Debug.Log("CREATURE_SMOKE_PASSED direct-solo,return-menu,multiplayer,board-switch");EditorApplication.Exit(0);
            }
        }
        catch(Exception e){Fail(e.ToString());}
    }
}
