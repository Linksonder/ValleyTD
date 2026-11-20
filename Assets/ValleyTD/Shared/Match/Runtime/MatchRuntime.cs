using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Monsters;
using ValleyTD.Towers;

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
    public MonsterCatalogAsset Catalog { get; private set; }
    public bool LocalCanBuild=>Summary!=null&&Summary.CanBuild&&!Summary.players[session.LocalBoard].eliminated&&!session.State.players[session.LocalBoard].bot;
    public bool LocalCanSummon=>Summary!=null&&Summary.CanSummon&&!Summary.players[session.LocalBoard].eliminated&&(Summary.players.Length==1||(Summary.players[session.LocalBoard].target>=0&&!Summary.players[Summary.players[session.LocalBoard].target].eliminated))&&!session.State.players[session.LocalBoard].bot;
    public void Initialize(MatchSession owner,Scene scene)
    {
        session=owner;bridge=gameObject.AddComponent<MatchNetworkBridge>();bridge.Initialize(owner,this);
        Catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(Catalog==null)throw new InvalidOperationException("Monster catalog is missing.");
        var monsterDefinitions=Catalog.CreateRuntimeCatalog();
        var map=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexMap>()).First();
        var route=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexEnemyRoute>()).First();
        var river=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>()).FirstOrDefault();riverStyle=river!=null?(int)river.Style:0;
        var definition=SceneBoardDefinition.Read(map,route);
        route.enabled=false; // The match uses the route data but hides its preview markers.
        foreach(var tower in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ArrowTower>()))tower.enabled=false;
        foreach(var tower in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RunekeeperLaserTower>()))tower.enabled=false;
        if(session.IsAuthority)
        {
            var rules=session.Rules.Copy();rules.waves=WaveSettingsAsset.LoadSettings();rules.towerProgression=TowerProgressionAsset.Load().CreateSettings();
            Engine=new MatchEngine(definition,session.State.players.Select(p=>p.bot).ToArray(),rules,monsterDefinitions);
            Publish();
        }
        view=gameObject.AddComponent<MatchBoardView>();view.Initialize(this,scene,map);
        var shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();shop.BindMatch(this);
        Debug.Log("MATCH_RUNTIME_READY players="+session.PlayerCount+" authoritative="+session.IsAuthority+" types="+string.Join(",",monsterDefinitions.Ids)+(Engine!=null?" seed="+Engine.Rules.seed:""));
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
        foreach(var slot in session.State.players)Summary.players[slot.board].name=slot.bot?"Bot "+(slot.board+1):slot.board==session.LocalBoard?"Host":"Player "+(slot.board+1);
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
        if(!snapshots.TryGetValue(i,out var result))result=new BoardSnapshot{matchId=session.State.matchId,board=i,heights=new float[board.Heights.Length],towers=new bool[board.Towers.Length],towerKinds=new int[board.Towers.Length],offers=new int[TowerStats.OfferCount],sold=new bool[TowerStats.OfferCount],towerLevels=new int[board.Heights.Length],towerShards=new int[board.Heights.Length],blessings=new int[board.Heights.Length],offerPrices=new int[TowerStats.OfferCount],offerUsable=new bool[TowerStats.OfferCount]};
        result.traitShards=(int[])board.TraitShards.Clone();result.towerDamageBonus=(float[])board.TowerDamageBonus.Clone();result.towerSpeedBonus=(float[])board.TowerSpeedBonus.Clone();
        result.traitAffinities=(int[])board.TraitAffinities.Clone();result.unlockedAffinities=(int[])board.UnlockedAffinities.Clone();
        result.hexBoxesOpened=board.HexBoxesOpened;result.hexBoxPending=board.HexBoxPending;result.pendingHexPiece=board.PendingHexPiece;result.hexBoxChoices=(int[])board.HexBoxChoices.Clone();
        result.sequence=sequence;result.openingRaisesRemaining=board.OpeningRaisesRemaining;result.lives=board.Lives;result.gold=board.Gold;result.riverStyle=riverStyle;result.justicarAffinity=board.JusticarAffinity;result.unlockedJusticarAffinity=board.UnlockedJusticarAffinity;
        Array.Copy(board.TowerLevels,result.towerLevels,board.TowerLevels.Length);Array.Copy(board.TowerShards,result.towerShards,board.TowerShards.Length);Array.Copy(board.Blessings,result.blessings,board.Blessings.Length);
        Array.Copy(board.Heights,result.heights,result.heights.Length);Array.Copy(board.Towers,result.towers,result.towers.Length);Array.Copy(board.Sold,result.sold,TowerStats.OfferCount);
        for(int n=0;n<TowerStats.OfferCount;n++){result.offers[n]=(int)board.Offers[n];result.offerPrices[n]=board.OfferPrice(board.Offers[n]);result.offerUsable[n]=board.OfferUsable(board.Offers[n]);} for(int n=0;n<board.TowerKinds.Length;n++)result.towerKinds[n]=(int)board.TowerKinds[n];
        int count=Math.Min(BoardSnapshot.MaxCreatures,board.Minions.Count),shots=Math.Min(BoardSnapshot.MaxShots,board.Shots.Count);
        ResizeItems(ref result.orcs,count);ResizeItems(ref result.shots,shots);
        for(int n=0;n<count;n++){var m=board.Minions[n];var o=result.orcs[n];o.id=m.id;o.p=m.position;o.yaw=m.yaw;o.hp=m.hp;o.maxHp=m.maxHp;o.speed=m.MovementSpeed;o.monsterId=m.monsterId;}
        for(int n=0;n<shots;n++)
        {
            var shot=board.Shots[board.Shots.Count-shots+n];var view=result.shots[n];
            view.id=shot.id;view.kind=(int)shot.kind;view.from=shot.from;view.to=shot.to;
            view.targetId=shot.targetId;view.duration=shot.duration;view.age=shot.age;
        }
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
        bool accepted=Engine.Execute(player,command);if(accepted){sequence++;Publish();}return accepted;
    }
    public void Watch(int board){if(board>=0&&board<session.PlayerCount)bridge.Watch(board);}
    public void ReceiveSummary(MatchSummary summary){if(!session.IsAuthority&&summary.matchId==session.State.matchId&&(Summary==null||summary.sequence>Summary.sequence))Summary=summary;}
    public void ReceiveBoard(BoardSnapshot snapshot)
    {
        if(snapshot==null||snapshot.matchId!=session.State.matchId||!snapshot.IsValid()||snapshot.orcs.Any(m=>!Catalog.TryGetPrefab(m.monsterId,out _)))return;
        if(snapshot.offers==null||snapshot.offers.Length!=TowerStats.OfferCount||snapshot.offers.Any(o=>o<0||o>=TowerStats.CardCount)||snapshot.sold==null||snapshot.sold.Length!=TowerStats.OfferCount||snapshot.gold<0)return;
        if(!snapshots.TryGetValue(snapshot.board,out var old)||snapshot.sequence>old.sequence)snapshots[snapshot.board]=snapshot;
    }
    private void OnDestroy()
    {
        if(view!=null)Destroy(view);if(bridge!=null)Destroy(bridge);
    }
}




