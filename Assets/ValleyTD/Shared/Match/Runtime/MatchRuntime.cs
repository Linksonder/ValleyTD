using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Monsters;
using ValleyTD.Towers;

/// <summary>Simulates owned boards; the host coordinates time and relays remote board reports.</summary>
public sealed class MatchRuntime : MonoBehaviour
{
    private MatchSession session;
    private MatchBoardView view;
    private MatchNetworkBridge bridge;
    private V2ViewScenes sceneViews;
    public LockstepController Lockstep { get; private set; }
    private readonly System.Collections.Generic.Dictionary<int,BoardSnapshot> snapshots=new System.Collections.Generic.Dictionary<int,BoardSnapshot>();
    private float accumulator,nextPublish;
    private BoardDefinition boardDefinition;
    private ValleyTD.Match.MonsterCatalog monsterCatalog;
    private int simulationTick,targetTick;
    private float nextReady,lastClockSync;
    private bool clientClockStarted;
    private double introStartsAt;
    private bool simulationStarted;
    private double SharedTime=>session.Net.IsListening?session.Net.ServerTime.Time:Time.realtimeSinceStartupAsDouble;
    private readonly System.Collections.Generic.Dictionary<int,int[]> giftRewards=new System.Collections.Generic.Dictionary<int,int[]>();
    private readonly System.Collections.Generic.Dictionary<int,int> ownerRevisions=new System.Collections.Generic.Dictionary<int,int>();
    private readonly System.Collections.Generic.Dictionary<int,PlayerSummary> reports=new System.Collections.Generic.Dictionary<int,PlayerSummary>();
    public bool OwnsBoard(int board)=>Engine!=null&&board>=0&&board<Engine.Boards.Length&&Engine.Simulates(board);
    public int SimulationTick=>simulationTick;
    private int testSpeedIndex;
    private static readonly int[] TestSpeeds={1,2,4,8};
    public int SimulationSpeed=>Summary?.simulationSpeed??1;
    public bool CombatPaused => session != null && session.Phase == MatchSession.SessionPhase.Playing &&
        (Engine != null ? Engine.CombatPaused : Summary != null && !Summary.finished && Summary.staged &&
            Summary.phase == RoundPhase.Combat && Summary.roundKind == StageRoundKind.Gift);
    private bool giftTimePaused;
    private float previousTimeScale;

    private void UpdateGiftPause()
    {
        if (CombatPaused)
        {
            if (!giftTimePaused) { previousTimeScale = Time.timeScale; giftTimePaused = true; }
            Time.timeScale = 0;
        }
        else RestoreGameTime();
    }

    private void RestoreGameTime()
    {
        if (!giftTimePaused) return;
        Time.timeScale = previousTimeScale;
        giftTimePaused = false;
    }

    private void OnDisable() => RestoreGameTime();
    public bool CanChangeTestSpeed=>session!=null&&!session.LockstepActive&&session.IsAuthority&&Engine!=null&&!Engine.Finished;
    public void CycleTestSpeed()
    {
        if(!CanChangeTestSpeed)return;
        testSpeedIndex=(testSpeedIndex+1)%TestSpeeds.Length;Publish();
    }
    private int sequence;
    private int riverStyle;
    private bool portalPreviews;
    private float nextPreviewPublish;
    public BoardPreviewBatch PreviewBatch { get; private set; }
    public int Sequence=>sequence;
    public double LastSimulationMilliseconds { get; private set; }
    public double LastPublishMilliseconds { get; private set; }
    public int LastTickCount { get; private set; }
    public int SnapshotCaptures { get; private set; }
    public int DetailedSnapshotCount=>snapshots.Count;
    public bool SoloDraft { get; private set; }
    public MatchEngine Engine { get; private set; }
    public MatchSummary Summary { get; private set; }
    private MatchSummary coordinatorSummary;
    public MatchSession Session=>session;
    public MatchBoardView View=>view;
    public bool IntroPlaying=>sceneViews!=null&&sceneViews.IntroPlaying;
    public bool PresentationPrepared=>sceneViews==null||sceneViews.OpeningReady;
    public bool IntroReleased=>Summary!=null&&Summary.introStartsAt>0&&SharedTime>=Summary.introStartsAt;
    public bool OpeningReady=>PresentationPrepared&&IntroReleased;
    public bool GameplayStarted=>session.IsAuthority||Lockstep!=null?simulationStarted:Summary?.simulationStarted==true;
    public bool HasSixIslandWorld=>sceneViews!=null;
    public Vector2 IslandMinimapPosition(int player)=>sceneViews.MinimapPosition(player);
    public int CameraZoomLevel=>view!=null?view.ZoomLevel:1;
    public bool HasCameraZoomLevels=>view!=null&&view.HasZoomLevels;
    public void SetCameraZoom(int level){if(sceneViews!=null)sceneViews.SetZoomLevel(level);else view?.SetZoomLevel(level);}
    public void ShowPlayerBoard(int player)
    {
        if(sceneViews!=null)sceneViews.ShowDetail(player);else view.ViewPlayer(player);
    }
    public MazeSettings Maze {get;private set;}
    public MonsterCatalogAsset Catalog { get; private set; }
    public bool LocalCanBuild=>GameplayStarted&&!IntroPlaying&&Summary!=null&&Summary.CanBuild&&!Summary.players[session.LocalBoard].eliminated&&!session.State.players[session.LocalBoard].bot;
    public bool LocalCanSummon=>GameplayStarted&&!IntroPlaying&&Summary!=null&&Summary.CanSummon&&!Summary.players[session.LocalBoard].eliminated&&(Summary.players.Length==1||(Summary.players[session.LocalBoard].target>=0&&!Summary.players[Summary.players[session.LocalBoard].target].eliminated))&&!session.State.players[session.LocalBoard].bot;
    public void Initialize(MatchSession owner,Scene scene)
    {
        var perf=System.Diagnostics.Stopwatch.StartNew();
        SoloDraft=scene.name=="Singleplayer"&&owner.PlayerCount==1;
        Maze=WaveSettingsAsset.LoadMazeSettings();
        session=owner;bridge=gameObject.AddComponent<MatchNetworkBridge>();bridge.Initialize(owner,this);
        if(session.LockstepActive)Lockstep=new LockstepController(this,session);
        Catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(Catalog==null)throw new InvalidOperationException("Monster catalog is missing.");
        var monsterDefinitions=Catalog.CreateRuntimeCatalog();
        var map=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexMap>()).First(m=>m.GetComponent<NeighbourBoardMarker>()==null);
        var route=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexEnemyRoute>()).First();
        var river=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RiverCrossingStyle>()).FirstOrDefault();riverStyle=river!=null?(int)river.Style:0;
        var definition=SceneBoardDefinition.Read(map,route);boardDefinition=definition;monsterCatalog=monsterDefinitions;portalPreviews=definition.Portals.Length==6||map.GetComponent<V2DetailScene>()!=null;
        route.enabled=false; // The match uses the route data but hides its preview markers.
        foreach(var tower in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ArrowTower>()))tower.enabled=false;
        foreach(var tower in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RunekeeperLaserTower>()))tower.enabled=false;
        if(session.IsAuthority)
        {
            var rules=session.Rules.Copy();rules.maze=Maze.Copy();rules.keepBotsAliveForTesting=false;rules.keepPlayersAliveForTesting=false;
            rules.waves=WaveSettingsAsset.LoadSettings();rules.towerProgression=TowerProgressionAsset.Load().CreateSettings();
            ConfigureSimulation(rules);
            Publish();
        }
        double setupMs=perf.Elapsed.TotalMilliseconds;
        view=gameObject.AddComponent<MatchBoardView>();view.Initialize(this,scene,map);
        var shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();shop.BindMatch(this);
        double viewMs=perf.Elapsed.TotalMilliseconds-setupMs;
        if(map.TryGetComponent<V2DetailScene>(out var detail))
        {
            sceneViews=gameObject.AddComponent<V2ViewScenes>();sceneViews.Initialize(this,scene,map,detail.neighbours);
        }
        Debug.Log($"TD_PERF runtime_init authority={session.IsAuthority} setup_ms={setupMs:F1} view_shop_ms={viewMs:F1} scene_views_ms={perf.Elapsed.TotalMilliseconds-setupMs-viewMs:F1} total_ms={perf.Elapsed.TotalMilliseconds:F1}");
        Debug.Log("MATCH_RUNTIME_READY players="+session.PlayerCount+" authoritative="+session.IsAuthority+" types="+string.Join(",",monsterDefinitions.Ids)+(Engine!=null?" seed="+Engine.Rules.seed:""));
        if(!session.IsAuthority)bridge.RequestSimulation(false);
    }
    public void ConfigureSimulation(MatchRules rules)
    {
        if(Engine!=null)return;
        // A guest may leave while another peer is still loading. All peers must
        // construct the original roster before applying the first takeover tick.
        Engine=new MatchEngine(boardDefinition,session.State.players.Select(p=>p.bot&&!p.replacement).ToArray(),rules,monsterCatalog,soloDraft:SoloDraft);
        Engine.SimulatedBoards=session.LockstepActive?null:session.State.players.Select(p=>p.board==session.LocalBoard&&!p.bot||session.IsAuthority&&p.bot).ToArray();
        if(!session.LockstepActive)
        {
            Engine.SummonDispatched+=(source,monster,round,multiplier)=>bridge.Transfer(source,monster,round,multiplier,null);
            Engine.UnitEscaped+=(source,unit)=>bridge.Transfer(source,null,unit.spawnRound,1,unit);
        }
        Lockstep?.InitializeState();
        sequence++;
        if(Lockstep!=null)RefreshLockstepPresentation();
        if(!session.IsAuthority){RefreshOwnedPlayerSummary();bridge.RequestSimulation(true);}
    }
    private void Update()
    {
        UpdateGiftPause();
        if(session.Phase!=MatchSession.SessionPhase.Playing)return;
        if(!session.IsAuthority&&(Engine==null||coordinatorSummary==null||!GameplayStarted)&&Time.unscaledTime>=nextReady){nextReady=Time.unscaledTime+.5f;bridge.RequestSimulation(Engine!=null);}
        if(Engine==null)return;
        if(session.IsAuthority&&!simulationStarted)
        {
            if(introStartsAt==0&&PresentationPrepared&&bridge.AllOpeningsReady)introStartsAt=SharedTime+.5;
            if(introStartsAt>0&&SharedTime>=introStartsAt&&!IntroPlaying&&bridge.AllIntrosFinished)
            {
                simulationStarted=true;nextPublish=0;
            }
        }
        if(!GameplayStarted||IntroPlaying)
        {
            accumulator=0;LastTickCount=0;LastSimulationMilliseconds=0;
            // Keep distributing initial state while the simulation clock is held.
            if(session.IsAuthority&&Time.unscaledTime>=nextPublish){nextPublish=Time.unscaledTime+.2f;Publish();}
            return;
        }
        if(Lockstep!=null){Lockstep.Update();return;}
        float frameSeconds=Mathf.Min(Time.unscaledDeltaTime,.25f);
        if(session.IsAuthority)accumulator+=frameSeconds*TestSpeeds[testSpeedIndex];
        else if(coordinatorSummary!=null)
        {
            if(!clientClockStarted)
            {
                // Align once at startup, then keep fractional tick time locally.
                accumulator=Mathf.Max(0,targetTick-simulationTick)*Engine.Rules.tickSeconds;
                clientClockStarted=true;
            }
            float hostSeconds=targetTick*Engine.Rules.tickSeconds+(Time.unscaledTime-lastClockSync)*SimulationSpeed;
            float localSeconds=simulationTick*Engine.Rules.tickSeconds+accumulator;
            float correction=Mathf.Clamp((hostSeconds-localSeconds)*.5f,-.1f,.1f);
            accumulator+=frameSeconds*SimulationSpeed*(1f+correction);
        }
        long started=System.Diagnostics.Stopwatch.GetTimestamp();LastTickCount=0;
        while(accumulator>=Engine.Rules.tickSeconds)
        {
            accumulator-=Engine.Rules.tickSeconds;
            Engine.Tick(Engine.Rules.tickSeconds);simulationTick++;sequence++;LastTickCount++;
        }
        LastSimulationMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        UpdateGiftPause();
        bridge.FlushTransfers();
        if(Time.unscaledTime>=nextPublish){nextPublish=Time.unscaledTime+.2f;Publish();}
    }
    private void Publish()
    {
        long started=System.Diagnostics.Stopwatch.GetTimestamp();
        if(Lockstep!=null)
        {
            // Startup metadata changes even while simulation ticks are held.
            // Clients reject repeated summary revisions, so the shared intro time
            // must receive a fresh revision before lockstep batches begin.
            if(session.IsAuthority)sequence++;
            RefreshLockstepPresentation();
            // Only startup metadata crosses this legacy channel in the experiment.
            if(session.IsAuthority&&!simulationStarted)bridge.Publish(Summary,new System.Collections.Generic.Dictionary<int,BoardSnapshot>());
            return;
        }
        if(!session.IsAuthority)
        {
            var local=Engine.CreatePlayerSummary(session.LocalBoard);
            RefreshOwnedPlayerSummary(local);
            bridge.ReportBoard(new OwnerBoardReport{snapshot=GetBoard(session.LocalBoard),player=local,giftRewards=Engine.Boards[session.LocalBoard].PendingGiftRewards});
            LastPublishMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            return;
        }
        Summary=Engine.Summary(session.State.matchId);Summary.simulationSpeed=TestSpeeds[testSpeedIndex];
        Summary.simulationTick=simulationTick;
        Summary.introStartsAt=introStartsAt;Summary.simulationStarted=simulationStarted;
        foreach(var report in reports)if(!OwnsBoard(report.Key))
        {
            var routing=Summary.players[report.Key];var state=report.Value;
            state.target=routing.target;state.incoming=routing.incoming;state.incomingPortal=routing.incomingPortal;state.outgoingPortal=routing.outgoingPortal;
            state.eliminated=routing.eliminated;state.lives=routing.lives;Summary.players[report.Key]=state;
        }
        foreach(var slot in session.State.players)Summary.players[slot.board].name=session.PlayerName(slot);
        sequence++;
        Summary.sequence=sequence;
        // Only materialize detailed state for subscribed boards. Hidden boards stay simulation data.
        for(int i=0;i<Engine.Boards.Length;i++)
            if(OwnsBoard(i)&&bridge.NeedsBoard(i))GetBoard(i);
        bridge.Publish(Summary,snapshots);
        if(portalPreviews&&Time.unscaledTime>=nextPreviewPublish)
        {
            nextPreviewPublish=Time.unscaledTime+1f;CapturePreviews();bridge.PublishPreviews(PreviewBatch);
        }
        LastPublishMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    }
    internal void ReleaseLockstepStart(){simulationStarted=true;}
    internal void SetLockstepMeasurements(int ticks,double milliseconds){LastTickCount=ticks;LastSimulationMilliseconds=milliseconds;}
    internal bool AdvanceLockstepTick(LockstepController.Batch batch)
    {
        bool accepted=true;
        foreach(var item in batch.commands)
        {
            bool result=!Engine.Bots[item.player]&&Engine.Execute(item.player,item.command);
            if(session.State.lockstepDiagnostics)Lockstep.RecordCommandResult(item.order,result);
            accepted&=result;
        }
        for(int i=0;i<Engine.Bots.Length;i++)
            if((batch.botMask&(1<<i))!=0&&!Engine.Bots[i])Engine.EnableBot(i);
        Engine.Tick(Engine.Rules.tickSeconds);simulationTick=batch.tick;sequence++;
        return accepted;
    }
    internal void RefreshLockstepPresentation()
    {
        Summary=Engine.Summary(session.State.matchId);Summary.sequence=sequence;Summary.simulationTick=simulationTick;
        Summary.simulationSpeed=1;Summary.simulationStarted=simulationStarted;
        Summary.introStartsAt=session.IsAuthority?introStartsAt:coordinatorSummary?.introStartsAt??0;
        foreach(var player in session.State.players)Summary.players[player.board].name=session.PlayerName(player);
        CapturePreviews();
    }
    private void OnGUI(){Lockstep?.DrawOverlay();}
    private BoardSnapshot Capture(int i)
    {
        SnapshotCaptures++;var board=Engine.Boards[i];
        if(!snapshots.TryGetValue(i,out var result))result=new BoardSnapshot{matchId=session.State.matchId,board=i,heights=new float[board.Heights.Length],towers=new bool[board.Towers.Length],towerKinds=new int[board.Towers.Length],offers=new int[TowerStats.OfferCount],sold=new bool[TowerStats.OfferCount],towerLevels=new int[board.Heights.Length],towerShards=new int[board.Heights.Length],blessings=new int[board.Heights.Length],offerPrices=new int[TowerStats.OfferCount],offerUsable=new bool[TowerStats.OfferCount]};
        result.minionOffers=(string[])board.MinionOffers.Clone();result.minionStock=(int[])board.MinionStock.Clone();result.hexPlacements=board.HexPlacements;
        result.runeCharges=board.RuneCharges==null?new float[board.Heights.Length]:(float[])board.RuneCharges.Clone();result.runePulses=board.RunePulses==null?new int[board.Heights.Length]:(int[])board.RunePulses.Clone();
        result.normalHexesBought=board.NormalHexesBought;
        result.towerStunRemaining=(float[])board.TowerStunRemaining.Clone();result.freeRefreshes=board.FreeRefreshes;result.shopRefreshRemaining=board.ShopRefreshRemaining;result.shopRevision=board.ShopRevision;
        result.upgradeStates=board.UpgradeStates.Select(u=>u.Copy()).ToArray();result.hasUpgradeSelection=board.UpgradeSelection!=null;result.upgradeSelection=board.UpgradeSelection?.Copy();result.upgradeRevision=board.UpgradeRevision;
        result.traitShards=(int[])board.TraitShards.Clone();result.towerDamageBonus=(float[])board.TowerDamageBonus.Clone();result.towerSpeedBonus=(float[])board.TowerSpeedBonus.Clone();
        result.illuminatedHexes=board.IlluminatedHexes.Select(h=>new ValleyTD.Towers.Behaviors.IlluminatedHex{sourceCell=h.sourceCell,cell=h.cell,damage=h.damage,remaining=h.remaining}).ToArray();
        result.traitAffinities=(int[])board.TraitAffinities.Clone();result.unlockedAffinities=(int[])board.UnlockedAffinities.Clone();
        result.routeRevision=board.RouteRevision;result.enemyRoute=board.PreferredHordePath.ToArray();result.inventory=board.Inventory.Select(s=>s?.Copy()).ToArray();result.mazeSettings=board.MazeRules.Copy();result.empoweredHexes=board.EmpoweredHexes.Select(e=>(int)e).ToArray();result.giftEmpoweredCells=(int[])board.GiftEmpoweredCells.Clone();result.pendingGiftChoice=board.PendingGiftChoice;result.giftsSkipped=board.GiftsSkipped;
        result.killFeedback=board.RecentKills.ToArray();result.storedHexPieces=board.StoredHexPieces.ToArray();result.equippedHexIndex=board.EquippedHexIndex;result.hexBoxes=board.HexBoxes;result.giftsGranted=board.GiftsGranted;result.giftsClaimed=board.GiftsClaimed;result.hexBoxesOpened=board.HexBoxesOpened;result.hexBoxPending=board.HexBoxPending;result.pendingHexPiece=board.PendingHexPiece;result.hexBoxChoices=(int[])board.HexBoxChoices.Clone();
        result.sequence=sequence;result.openingRaisesRemaining=board.OpeningRaisesRemaining;result.lives=board.Lives;result.gold=board.Gold;result.riverStyle=riverStyle;result.justicarAffinity=board.JusticarAffinity;result.unlockedJusticarAffinity=board.UnlockedJusticarAffinity;
        Array.Copy(board.TowerLevels,result.towerLevels,board.TowerLevels.Length);Array.Copy(board.TowerShards,result.towerShards,board.TowerShards.Length);Array.Copy(board.Blessings,result.blessings,board.Blessings.Length);
        Array.Copy(board.Heights,result.heights,result.heights.Length);Array.Copy(board.Towers,result.towers,result.towers.Length);Array.Copy(board.Sold,result.sold,TowerStats.OfferCount);
        for(int n=0;n<TowerStats.OfferCount;n++){result.offers[n]=(int)board.Offers[n];result.offerPrices[n]=board.OfferPrice(board.Offers[n]);result.offerUsable[n]=board.OfferUsable(board.Offers[n]);} for(int n=0;n<board.TowerKinds.Length;n++)result.towerKinds[n]=(int)board.TowerKinds[n];
        var living=board.Minions.Where(m=>m.hp>0).Take(BoardSnapshot.MaxCreatures).ToArray();
        int count=living.Length,shots=Math.Min(BoardSnapshot.MaxShots,board.Shots.Count);
        ResizeItems(ref result.orcs,count);ResizeItems(ref result.shots,shots);
        for(int n=0;n<count;n++){var m=living[n];var o=result.orcs[n];o.visualScale=m.visualScale;o.id=m.id;o.p=m.position;o.yaw=m.yaw;o.hp=m.hp;o.maxHp=m.maxHp;o.baseSpeed=m.speed;o.speed=m.MovementSpeed;o.monsterId=m.monsterId;
            o.bossReward=m.bossReward;o.healPulse=m.healPulse;o.projectileShieldRadius=m.projectileShieldRadius;o.guardianCooldown=m.guardianCooldown;o.guardianRemaining=m.guardianRemaining;o.speedAuraApplied=m.speedAuraApplied;o.packBonus=m.packBonus;o.shield=m.shield;o.sporeShieldRemaining=m.sporeShieldRemaining;o.auraHealRemaining=m.auraHealRemaining;o.corruptionStacks=m.corruptionStacks;o.runes=m.runes.Select(r=>new RuneMark{damage=r.damage,sourceCell=r.sourceCell}).ToArray();o.cell=m.cell;o.next=m.next;o.attacker=m.attacker;o.spawnRound=m.spawnRound;o.killGold=m.killGold;o.leakDamage=m.leakDamage;o.groundRadius=m.groundRadius;
        }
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
        if(OwnsBoard(board)&&(snapshot==null||snapshot.sequence!=sequence))
            snapshots[board]=snapshot=Capture(board);
        return snapshot;
    }
    private void CapturePreviews()
    {
        if(PreviewBatch==null)PreviewBatch=new BoardPreviewBatch{matchId=session.State.matchId,boards=new BoardPreview[Engine.Boards.Length]};
        PreviewBatch.sequence=sequence;
        for(int i=0;i<Engine.Boards.Length;i++)
        {
            if(!OwnsBoard(i))
            {
                if(snapshots.TryGetValue(i,out var remote))PreviewBatch.boards[i]=new BoardPreview{board=i,revision=remote.sequence,heights=remote.heights,towers=remote.towers,towerKinds=remote.towerKinds,route=remote.enemyRoute};
                // Until its first report, show the authored empty board.
                if(PreviewBatch.boards[i]!=null)continue;
            }
            var board=Engine.Boards[i];var preview=PreviewBatch.boards[i];
            if(preview==null)preview=PreviewBatch.boards[i]=new BoardPreview{board=i,heights=new float[board.Heights.Length],towers=new bool[board.Towers.Length]};
            bool changed=preview.revision==0;
            if(preview.towerKinds==null){preview.towerKinds=new int[board.TowerKinds.Length];changed=true;}
            var previewRoute=board.PreferredHordePath;
            if(preview.route==null||!preview.route.SequenceEqual(previewRoute)){preview.route=previewRoute.ToArray();changed=true;}
            for(int cell=0;cell<board.Heights.Length;cell++)
            {
                if(preview.heights[cell]!=board.Heights[cell]||preview.towers[cell]!=board.Towers[cell])changed=true;
                if(preview.towerKinds[cell]!=(int)board.TowerKinds[cell])changed=true;
                preview.towerKinds[cell]=(int)board.TowerKinds[cell];
                preview.heights[cell]=board.Heights[cell];preview.towers[cell]=board.Towers[cell];
            }
            if(changed)preview.revision++;
        }
    }
    public BoardPreview GetPreview(int board)
    {
        if(PreviewBatch==null||board<0||board>=session.PlayerCount)return null;
        return Array.Find(PreviewBatch.boards,p=>p.board==board);
    }
    public void ReceivePreviews(BoardPreviewBatch batch)
    {
        if(!portalPreviews||session.IsAuthority||batch==null||batch.matchId!=session.State.matchId||!batch.IsValid(session.PlayerCount))return;
        if(PreviewBatch==null||batch.sequence>PreviewBatch.sequence)PreviewBatch=batch;
    }
    public bool Command(PlayerCommand command)
    {
        if(command==null||session.SoundSettingsOpen)return false;
        if(Lockstep!=null)return GameplayStarted&&!IntroPlaying&&Lockstep.Submit(command);
        return Execute(session.LocalBoard,command,false);
    }
    public bool Execute(int player,PlayerCommand command,bool remote)
    {
        if(Lockstep!=null)return player==session.LocalBoard&&Lockstep.Submit(command);
        if(!OwnsBoard(player)||session.Phase!=MatchSession.SessionPhase.Playing||Engine.Bots[player]||Summary!=null&&Summary.finished)return false;
        bool accepted=Engine.Execute(player,command);
        if(accepted)
        {
            sequence++;
            var local=Engine.CreatePlayerSummary(player);
            if(session.IsAuthority)
            {
                local.name=session.PlayerName(session.State.players[player]);
                Summary=(Summary??Engine.Summary(session.State.matchId)).WithPlayer(local);
            }
            else RefreshOwnedPlayerSummary(local);
            // Owned state changes immediately; the existing publish cadence batches network reports.
        }
        return accepted;
    }
    public void WatchVisibleBoards(int primary,int[] boards){bridge.WatchVisible(primary,boards);}
    public void Watch(int board){if(board>=0&&board<session.PlayerCount)bridge.Watch(board);}
    private void RefreshOwnedPlayerSummary(PlayerSummary local=null)
    {
        if(session.IsAuthority||Engine==null||coordinatorSummary==null)return;
        int id=session.LocalBoard;if(!OwnsBoard(id))return;
        if(local==null)local=Engine.CreatePlayerSummary(id);
        var routing=coordinatorSummary.players[id];
        local.name=routing.name;local.target=routing.target;local.incoming=routing.incoming;
        local.incomingPortal=routing.incomingPortal;local.outgoingPortal=routing.outgoingPortal;
        // The owner supplies economy and stock; the coordinator supplies routing and match phase.
        Summary=coordinatorSummary.WithPlayer(local);
    }
    public void ReceiveSummary(MatchSummary summary)
    {
        if(Lockstep!=null&&GameplayStarted)return;
        if(session.IsAuthority||summary.matchId!=session.State.matchId||coordinatorSummary!=null&&summary.sequence<=coordinatorSummary.sequence)return;
        coordinatorSummary=summary;Summary=summary;targetTick=summary.simulationTick;lastClockSync=Time.unscaledTime;
        if(Lockstep!=null)return;
        if(Engine==null)return;
        foreach(var player in summary.players)
        {
            var board=Engine.Boards[player.id];
            if(!OwnsBoard(player.id)){board.Gold=player.gold;board.Lives=player.lives;}
            if(player.eliminated)board.Eliminate();
        }
        Engine.SynchronizeTargets(summary.players.Select(p=>p.target).ToArray());
        RefreshOwnedPlayerSummary();
    }
    public string LastBoardRejection {get;private set;}
    public bool ReceiveOwnerReport(int owner,OwnerBoardReport report)
    {
        if(!session.IsAuthority||OwnsBoard(owner)||report?.snapshot==null||report.player==null||report.snapshot.board!=owner||report.player.id!=owner){LastBoardRejection="report identity";return false;}
        LastBoardRejection=null;
        var player=report.player;var snapshot=report.snapshot;
        // A delayed report must never revive a board already eliminated by the coordinator.
        if(Engine.Boards[owner].Eliminated){player.eliminated=true;player.lives=0;snapshot.lives=0;}
        if(snapshot.unlockedAffinities==null||snapshot.storedHexPieces==null||snapshot.hexBoxChoices==null||snapshot.empoweredHexes==null||snapshot.giftEmpoweredCells==null||snapshot.inventory==null){LastBoardRejection="required arrays";return false;}
        if(snapshot.heights==null||snapshot.heights.Length!=Engine.Boards[owner].Heights.Length||snapshot.orcs==null||snapshot.orcs.Any(m=>m==null||m.cell<0||m.cell>=snapshot.heights.Length||m.next< -1||m.next>=snapshot.heights.Length||m.attacker< -1||m.attacker>=session.PlayerCount||m.spawnRound<0||m.killGold<0||m.leakDamage<0||float.IsNaN(m.groundRadius)||float.IsInfinity(m.groundRadius)||m.groundRadius<=0)){LastBoardRejection="creature state or board size";return false;}
        if(report.giftRewards==null||report.giftRewards.Length!=snapshot.giftsGranted-snapshot.giftsClaimed||report.giftRewards.Any(r=>r<1||r>999)){LastBoardRejection="pending gift rewards";return false;}
        if(player.minionOffers==null||player.minionStock==null||snapshot.minionOffers==null||snapshot.minionStock==null||!player.minionOffers.SequenceEqual(snapshot.minionOffers)||!player.minionStock.SequenceEqual(snapshot.minionStock)||player.hexPlacements!=snapshot.hexPlacements){LastBoardRejection="shop state mismatch";return false;}
        if(player.gold!=snapshot.gold||player.lives!=snapshot.lives||player.eliminated&&player.lives!=0||player.income<0||player.queued<0||player.queued>1000||player.incomePayments<0||player.lastIncomePayment<0||player.summonPurchases<0||player.lastPurchasedMonster!=null&&player.lastPurchasedMonster.Length>64||player.minions<0||player.pendingSpawns<0||player.towers<0||player.towers>snapshot.heights.Length){LastBoardRejection="player state mismatch";return false;}
        if(ownerRevisions.TryGetValue(owner,out int previous)&&snapshot.sequence<=previous){LastBoardRejection="stale revision";return false;}
        int revision=snapshot.sequence;if(revision<=0){LastBoardRejection="invalid revision";return false;}
        snapshot.sequence=++sequence;
        ReceiveBoard(snapshot);
        if(!snapshots.TryGetValue(owner,out var accepted)||!ReferenceEquals(accepted,snapshot)){LastBoardRejection=LastBoardRejection??"snapshot rejected";return false;}
        ownerRevisions[owner]=revision;
        player.bot=false;player.target=Engine.Targets[owner];
        reports[owner]=player;
        giftRewards[owner]=report.giftRewards;
        Engine.Boards[owner].Gold=player.gold;Engine.Boards[owner].Lives=player.lives;
        if(player.eliminated||player.lives<=0)Engine.Boards[owner].Eliminate();
        return true;
    }
    private static SimMinion RestoreRunes(SimMinion minion,RuneMark[] runes){if(runes!=null)minion.runes.AddRange(runes.Select(r=>new RuneMark{damage=r.damage,sourceCell=r.sourceCell}));return minion;}
    public void TakeOverBoard(int owner)
    {
        if(Engine==null)return;
        if(snapshots.TryGetValue(owner,out var s)&&reports.TryGetValue(owner,out var player))
        {
            var board=Engine.Boards[owner];
            board.RestoreResumeState(new BoardResumeState{heights=s.heights,towers=s.towers,kinds=s.towerKinds.Select(k=>(TowerKind)k).ToArray(),offers=s.offers.Select(k=>(OfferKind)k).ToArray(),sold=s.sold,
                upgradeStates=s.upgradeStates,upgradeSelection=s.upgradeSelection,upgradeRevision=s.upgradeRevision,levels=s.towerLevels,shards=s.towerShards,blessings=s.blessings,damage=s.towerDamageBonus,speed=s.towerSpeedBonus,traitShards=s.traitShards,unlocked=s.unlockedAffinities,
                inventory=s.inventory,empowerment=s.empoweredHexes.Select(e=>(HexEmpowerment)e).ToArray(),giftCells=s.giftEmpoweredCells,stored=s.storedHexPieces,choices=s.hexBoxChoices,giftRewards=giftRewards[owner],
                runeCharges=s.runeCharges,runePulses=s.runePulses,minionOffers=s.minionOffers,minionStock=s.minionStock,hexPlacements=s.hexPlacements,towerStunRemaining=s.towerStunRemaining,freeRefreshes=s.freeRefreshes,shopRefreshRemaining=s.shopRefreshRemaining,normalHexesBought=s.normalHexesBought,gold=s.gold,lives=s.lives,income=player.income,hexBoxes=s.hexBoxes,giftsGranted=s.giftsGranted,giftsClaimed=s.giftsClaimed,hexBoxesOpened=s.hexBoxesOpened,pendingPiece=s.pendingHexPiece,
                equipped=s.equippedHexIndex,pendingGift=s.pendingGiftChoice,giftsSkipped=s.giftsSkipped,hexPending=s.hexBoxPending});
            board.RestorePeerMinions(s.orcs.Select(m=>RestoreRunes(new SimMinion{id=m.id,position=m.p,cell=m.cell,next=m.next,hp=m.hp,maxHp=m.maxHp,speed=m.baseSpeed>0?m.baseSpeed:m.speed,yaw=m.yaw,visualScale=m.visualScale,
                bossReward=m.bossReward,healPulse=m.healPulse,guardianCooldown=m.guardianCooldown,guardianRemaining=m.guardianRemaining,speedAuraApplied=m.speedAuraApplied,packBonus=m.packBonus,shield=m.shield,sporeShieldRemaining=m.sporeShieldRemaining,auraHealRemaining=m.auraHealRemaining,monsterId=m.monsterId,attacker=m.attacker,spawnRound=m.spawnRound,killGold=m.killGold,leakDamage=m.leakDamage,groundRadius=m.groundRadius},m.runes)));
        }
        Engine.EnableBot(owner);reports.Remove(owner);snapshots.Remove(owner);sequence++;
    }
    public void ReceiveBoard(BoardSnapshot snapshot)
    {
        if(snapshot==null||snapshot.matchId!=session.State.matchId||OwnsBoard(snapshot.board))return;
        snapshot.RestoreEmptyInventorySlots();
        if(snapshot.orcs==null||snapshot.orcs.Any(m=>m==null||m.runes!=null&&(m.runes.Length>32||m.runes.Any(r=>r==null||r.damage<0||r.sourceCell<0||r.sourceCell>=snapshot.heights?.Length))))return;
        if(!snapshot.TryValidate(out var reason)){LastBoardRejection="snapshot: "+reason;return;}
        if(snapshot.orcs.Any(m=>!Catalog.TryGetPrefab(m.monsterId,out _))){LastBoardRejection="unknown creature prefab";return;}
        if(snapshot.offers==null||snapshot.offers.Length!=TowerStats.OfferCount||snapshot.offers.Any(o=>o<0||o>=TowerStats.CardCount)||snapshot.sold==null||snapshot.sold.Length!=TowerStats.OfferCount||snapshot.gold<0)return;
        if(!snapshots.TryGetValue(snapshot.board,out var old)||snapshot.sequence>old.sequence)snapshots[snapshot.board]=snapshot;
    }
    private void OnDestroy()
    {
        Lockstep?.Dispose();
        RestoreGameTime();
        if(sceneViews!=null)Destroy(sceneViews);if(view!=null)Destroy(view);if(bridge!=null)Destroy(bridge);
    }
}




