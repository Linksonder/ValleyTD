// Historical two-species smoke helper. For the current 16-creature catalog use CreatureChecks.cs.
// Copied into Assets/Editor of the isolated validation project only.
// Run with Unity -batchmode -executeMethod MatchSmoke.Start (do not pass -quit).
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;

public static class MatchSmoke
{
    private const string Active="ValleyTD.MatchSmoke.Active";
    private static int stage;
    private static double deadline;
    private static MatchSession session;

    public static void Start()
    {
        SessionState.SetBool(Active,true);
        SessionState.SetBool(Active+".Direct",false);
        EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity");
        Register();EditorApplication.EnterPlaymode();
    }

    public static void StartDirect()
    {
        SessionState.SetBool(Active,true);SessionState.SetBool(Active+".Direct",true);
        EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");
        Register();EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Register()
    {
        if(!SessionState.GetBool(Active,false))return;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
    }

    private static void Log(string text,string stack,LogType type)
    {
        if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)Fail("Runtime log: "+text);
    }

    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Fail(string message)
    {
        SessionState.SetBool(Active,false);EditorApplication.update-=Tick;
        Application.logMessageReceived-=Log;
        Debug.LogError("MATCH_SMOKE_FAILED: "+message);EditorApplication.Exit(1);
    }

    private static void CheckView(MatchRuntime runtime)
    {
        Require(runtime.View.VisibleMonsterTypes.SequenceEqual(new[]{"orc","skeleton"}),"Both types must be visible");
        var snapshot=runtime.GetBoard(runtime.View.ViewedPlayer);
        var copy=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(snapshot));
        Require(copy.IsValid(),"Captured snapshot must survive JSON validation");
        Require(copy.orcs.Select(m=>m.monsterId).Distinct().Count()==2,"Snapshot must contain both IDs");
        var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(runtime.View);
        copy.sequence=runtime.Sequence+100;
        visual.Apply(copy,.05f);CheckModels();
        // Simulate a remote board switch with the same unit IDs but different types.
        copy.board=copy.board==0?1:0;
        foreach(var unit in copy.orcs)unit.monsterId=unit.monsterId=="orc"?"skeleton":"orc";
        copy.sequence++;
        visual.Apply(copy,.05f);CheckModels();
        // Clear/recreate to exercise the per-type recycled actor pools.
        var units=copy.orcs;copy.orcs=Array.Empty<BoardSnapshot.Orc>();copy.sequence++;
        visual.Apply(copy,.05f);Require(visual.ActorCount==0,"Snapshot clear must release actors");
        copy.orcs=units;copy.sequence++;visual.Apply(copy,.05f);CheckModels();
        // Force presentation to reset back to the actual selected board on its next update.
        copy.board=-1;copy.sequence++;copy.orcs=Array.Empty<BoardSnapshot.Orc>();visual.Apply(copy,.05f);
    }

    private static void CheckModels()
    {
        var root=GameObject.Find("Board Visual Actors");Require(root!=null,"Visual root missing");
        foreach(Transform actor in root.transform)
        {
            if(!actor.gameObject.activeSelf||!actor.name.StartsWith("Minion "))continue;
            string id=actor.name.Substring(7);
            var body=actor.GetChild(0);
            Require(body.name==(id=="orc"?"OrcAnimated(Clone)":"Skeleton(Clone)"),"Pool returned incorrect prefab for "+id);
            var animator=body.GetComponentInChildren<Animator>();
            if(id=="orc")Require(animator!=null&&animator.runtimeAnimatorController!=null,"Orc animation lost");
            var renderers=body.GetComponentsInChildren<Renderer>();Require(renderers.Length>0,"Missing model renderers");
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            var route=UnityEngine.Object.FindFirstObjectByType<HexEnemyRoute>(FindObjectsInactive.Include);
            float expected=new SerializedObject(route).FindProperty("monsterHeight").floatValue;
            Require(Mathf.Abs(bounds.size.y-expected)<expected*.35f,"Unexpected normalized model height: "+bounds.size.y);
            Require(Mathf.Abs(bounds.min.y-actor.position.y)<.15f,"Model is not grounded: "+id);
        }
    }

    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(deadline==0)deadline=EditorApplication.timeSinceStartup+90;
        if(EditorApplication.timeSinceStartup>deadline){Fail("Timeout at stage "+stage);return;}
        try
        {
            if(session==null)session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();
            if(session==null)return;
            if(stage==0)
            {
                if(SessionState.GetBool(Active+".Direct",false))
                {
                    Require(session.Runtime?.Engine!=null,"Direct scene did not bootstrap shared solo");
                    for(int i=0;i<500;i++)session.Runtime.Engine.Tick(.05f);
                    stage=1;return;
                }
                var rules=session.Rules;rules.buildSeconds=.2f;rules.rotationSeconds=.1f;rules.combatSeconds=3;
                rules.restSeconds=.5f;rules.tickSeconds=.05f;rules.waveInterval=.2f;rules.startingLives=1000;rules.startingGold=1000;
                Require(session.StartSimulation(1),"Solo entry failed");stage=1;
            }
            else if(stage==1)
            {
                var runtime=session.Runtime;
                if(runtime?.View==null||!runtime.View.IsReady||runtime.View.VisibleMonsterTypes.Length<2)return;
                Require(session.PlayerCount==1&&!session.Net.IsListening,"Solo opened network or extra boards");
                Require(runtime.Engine.Targets[0]==-1&&runtime.LocalCanSummon,"Solo summon action unavailable");
                Require(!UnityEngine.Object.FindFirstObjectByType<HexEnemyRoute>(FindObjectsInactive.Include).enabled,"Legacy spawner active");
                Require(!UnityEngine.Object.FindObjectsByType<ArrowTower>(FindObjectsSortMode.None).Any(t=>t.enabled),"Legacy tower active");
                CheckView(runtime);
                Debug.Log("MATCH_SMOKE_SOLO_OK types=orc,skeleton snapshots-and-pools=ok");
                if(SessionState.GetBool(Active+".Direct",false))
                {
                    SessionState.SetBool(Active,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
                    Debug.Log("MATCH_SMOKE_DIRECT_PASSED");EditorApplication.Exit(0);return;
                }
                session.ReturnToMenu();stage=2;
            }
            else if(stage==2)
            {
                if(session.Phase!=MatchSession.SessionPhase.Menu)return;
                Require(session.StartSimulation(3),"Multiplayer local entry failed");stage=3;
            }
            else if(stage==3)
            {
                var runtime=session.Runtime;
                if(runtime?.View==null||!runtime.View.IsReady||runtime.View.VisibleMonsterTypes.Length<2)return;
                Require(PortalRingPlanner.IsSingleRing(runtime.Engine.Targets),"Multiplayer ring invalid");
                CheckView(runtime);Require(runtime.View.ViewPlayer(1),"Could not view opponent");stage=4;
            }
            else if(stage==4)
            {
                if(session.Runtime.View.VisibleMonsterTypes.Length<2)return;
                CheckView(session.Runtime);Require(session.Runtime.View.ViewPlayer(0),"Could not return to own board");
                Debug.Log("MATCH_SMOKE_MULTIPLAYER_OK players=3 snapshots-and-board-switches=ok");
                SessionState.SetBool(Active,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
                Debug.Log("MATCH_SMOKE_PASSED");EditorApplication.Exit(0);
            }
        }
        catch(Exception e){Fail(e.ToString());}
    }
}

