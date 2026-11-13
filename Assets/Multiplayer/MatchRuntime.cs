using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

/// <summary>Owns the authoritative fixed-step match; clients only consume snapshots and issue commands.</summary>
public sealed class MatchRuntime : MonoBehaviour
{
    private MatchSession session;
    private MatchBoardView view;
    private MatchNetworkBridge bridge;
    private readonly System.Collections.Generic.Dictionary<int,BoardSnapshot> snapshots=new System.Collections.Generic.Dictionary<int,BoardSnapshot>();
    private float accumulator,nextPublish;
    private int sequence;
    private int riverStyle;
    public int Sequence=>sequence;
    public double LastSimulationMilliseconds { get; private set; }
    public double LastPublishMilliseconds { get; private set; }
    public int LastTickCount { get; private set; }
    public int SnapshotCaptures { get; private set; }
    public int DetailedSnapshotCount=>snapshots.Count;
    public MatchEngine Engine { get; private set; }
    public MatchSummary Summary { get; private set; }
    public MatchSession Session=>session;
    public MatchBoardView View=>view;
    public bool LocalCanBuild=>Summary!=null&&Summary.CanBuild&&!session.State.players[session.LocalBoard].bot;
    public bool LocalCanSummon=>Summary!=null&&Summary.CanSummon&&!session.State.players[session.LocalBoard].bot;
    public void Initialize(MatchSession owner,Scene scene)
    {
        session=owner;bridge=gameObject.AddComponent<MatchNetworkBridge>();bridge.Initialize(owner,this);
        var map=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexMap>()).First();
        var route=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexEnemyRoute>()).First();
        var river=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>()).FirstOrDefault();riverStyle=river!=null?(int)river.Style:0;
        var definition=SceneBoardDefinition.Read(map,route);
        route.enabled=false; // Legacy solo spawner is never used inside an authoritative match.
        foreach(var tower in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ArrowTower>()))tower.enabled=false;
        if(session.IsAuthority)
        {
            Engine=new MatchEngine(definition,session.State.players.Select(p=>p.bot).ToArray(),session.Rules);
            Publish();
        }
        view=gameObject.AddComponent<MatchBoardView>();view.Initialize(this,scene,map,route);
        var shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();shop.BindMatch(this);
        Debug.Log("MATCH_RUNTIME_READY players="+session.PlayerCount+" authoritative="+session.IsAuthority);
    }
    private void Update()
    {
        if(session.Phase!=MatchSession.SessionPhase.Playing||Engine==null)return;
        accumulator+=Mathf.Min(Time.unscaledDeltaTime,.25f);
        long started=System.Diagnostics.Stopwatch.GetTimestamp();LastTickCount=0;
        while(accumulator>=Engine.Rules.tickSeconds){accumulator-=Engine.Rules.tickSeconds;Engine.Tick(Engine.Rules.tickSeconds);sequence++;LastTickCount++;}
        LastSimulationMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        if(Time.unscaledTime>=nextPublish){nextPublish=Time.unscaledTime+.2f;Publish();}
    }
    private void Publish()
    {
        long started=System.Diagnostics.Stopwatch.GetTimestamp();
        Summary=Engine.Summary(session.State.matchId);
        foreach(var slot in session.State.players)Summary.players[slot.board].name=slot.bot?"Bot "+(slot.board+1):slot.board==session.LocalBoard?"Host":"Speler "+(slot.board+1);
        sequence++;
        Summary.sequence=sequence;
        // Only materialize detailed state for subscribed boards. Hidden boards stay simulation data.
        for(int i=0;i<Engine.Boards.Length;i++)
            if(bridge.NeedsBoard(i))GetBoard(i);
        bridge.Publish(Summary,snapshots);
        LastPublishMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    }
    private BoardSnapshot Capture(int i)
    {
        SnapshotCaptures++;var board=Engine.Boards[i];
        if(!snapshots.TryGetValue(i,out var result))result=new BoardSnapshot{matchId=session.State.matchId,board=i,heights=new float[board.Heights.Length],towers=new bool[board.Towers.Length],towerKinds=new int[board.Towers.Length],offers=new int[5],sold=new bool[5]};
        result.sequence=sequence;result.lives=board.Lives;result.gold=board.Gold;result.riverStyle=riverStyle;
        Array.Copy(board.Heights,result.heights,result.heights.Length);Array.Copy(board.Towers,result.towers,result.towers.Length);Array.Copy(board.Sold,result.sold,5);
        for(int n=0;n<5;n++)result.offers[n]=(int)board.Offers[n]; for(int n=0;n<board.TowerKinds.Length;n++)result.towerKinds[n]=(int)board.TowerKinds[n];
        int count=Math.Min(256,board.Minions.Count),shots=Math.Min(128,board.Shots.Count);
        ResizeItems(ref result.orcs,count);ResizeItems(ref result.shots,shots);
        for(int n=0;n<count;n++){var m=board.Minions[n];var o=result.orcs[n];o.id=m.id;o.p=m.position;o.yaw=m.yaw;o.hp=m.hp;o.maxHp=m.maxHp;o.speed=m.speed;o.model=0;}
        for(int n=0;n<shots;n++){result.shots[n].id=board.Shots[n].id;result.shots[n].kind=(int)board.Shots[n].kind;result.shots[n].from=board.Shots[n].from;result.shots[n].to=board.Shots[n].to;}
        int beams=0;for(int cell=0;cell<board.BeamTargets.Length;cell++)if(board.BeamTargets[cell]>0)beams++;
        ResizeItems(ref result.beams,beams);int beamIndex=0;
        for(int cell=0;cell<board.BeamTargets.Length;cell++)if(board.BeamTargets[cell]>0)
        {
            var beam=result.beams[beamIndex++];beam.cell=cell;beam.target=board.BeamTargets[cell];beam.from=board.Definition.Cells[cell].position+Vector3.up*(board.Heights[cell]+TowerStats.MuzzleHeight(TowerKind.Runekeeper));beam.to=board.BeamEnds[cell];
        }
        return result;
    }
    private static void ResizeItems<T>(ref T[] items,int count) where T:class,new()
    {
        if(items==null)items=new T[count];else if(items.Length!=count)Array.Resize(ref items,count);
        for(int n=0;n<count;n++)if(items[n]==null)items[n]=new T();
    }
    public BoardSnapshot GetBoard(int board)
    {
        snapshots.TryGetValue(board,out var snapshot);
        if(Engine!=null&&board>=0&&board<Engine.Boards.Length&&(snapshot==null||snapshot.sequence!=sequence))
            snapshots[board]=snapshot=Capture(board);
        return snapshot;
    }
    public bool Command(PlayerCommand command)
    {
        if(command==null)return false;
        if(session.IsAuthority)return Execute(session.LocalBoard,command,false);
        bridge.Send(command);return true;
    }
    public bool Execute(int player,PlayerCommand command,bool remote)
    {
        if(Engine==null||player<0||player>=Engine.Boards.Length||session.Phase!=MatchSession.SessionPhase.Playing||Engine.Bots[player])return false;
        bool accepted=Engine.Execute(player,command);if(accepted)Publish();return accepted;
    }
    public void Watch(int board){if(board>=0&&board<session.PlayerCount)bridge.Watch(board);}
    public void ReceiveSummary(MatchSummary summary){if(!session.IsAuthority&&summary.matchId==session.State.matchId)Summary=summary;}
    public void ReceiveBoard(BoardSnapshot snapshot)
    {
        if(snapshot.matchId!=session.State.matchId||!snapshot.IsValid())return;
        if(snapshot.offers==null||snapshot.offers.Length!=5||snapshot.offers.Any(o=>o<0||o>3)||snapshot.sold==null||snapshot.sold.Length!=5||snapshot.gold<0)return;
        if(!snapshots.TryGetValue(snapshot.board,out var old)||snapshot.sequence>old.sequence)snapshots[snapshot.board]=snapshot;
    }
    private void OnDestroy()
    {
        if(view!=null)Destroy(view);if(bridge!=null)Destroy(bridge);
    }
}




