using System;
using System.Linq;
using ValleyTD.Match;
using UnityEngine;
public static class ProgressionChecks
{
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    public static int Main()
    {
        try
        {
            var rounds=new[]{StageRoundKind.Attack,StageRoundKind.Attack,StageRoundKind.Attack,StageRoundKind.Gift,StageRoundKind.Attack,StageRoundKind.Attack,StageRoundKind.Boss,StageRoundKind.Portal};
            var rules=new MatchRules{buildSeconds=1,waves=new WaveSettings{useStages=true,progression=new[]{new WaveRecipe{groups=new[]{new WaveGroup{monsterId="orc",count=1}}}},stages=Enumerable.Range(1,5).Select(n=>new MatchStage{name="Stage "+n,rounds=rounds.Select(k=>new StageRound{kind=k,seconds=1,buildSeconds=1,reward=k==StageRoundKind.Gift?StageReward.HexBox:StageReward.None}).ToArray()}).ToArray()}};
            rules.Validate();var clock=new PhaseClock(rules);Check(clock.Round==0&&clock.Entry.kind==StageRoundKind.Gift,"Start with gift round");clock.Advance(12);clock.Advance(8);Check(clock.Round==1&&clock.Phase==RoundPhase.Combat,"Opening attack");
            clock.Advance(2,true);Check(clock.Round==1&&clock.Remaining==0,"Must wait for survivors");
            int portals=0;clock.Changed+=p=>{if(p==RoundPhase.PortalRotation)portals++;};
            for(int i=0;i<100&&!clock.Complete;i++)clock.Advance(1);
            Check(clock.Complete&&clock.Round==40&&portals==5,"Must stop after fifth stage and retain five portals");
            clock.Advance(500);Check(clock.Round==40,"No stage six");
            var copy=rules.Copy();copy.waves.stages[0].rounds[0].seconds=99;Check(rules.waves.stages[0].rounds[0].seconds==1,"Stage copies isolated");
            var cells=Enumerable.Range(0,14).SelectMany(x=>Enumerable.Range(0,12).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            var board=new BoardSimulation(new BoardDefinition(cells,Vector2Int.zero,new Vector2Int(13,11)),new MatchRules(),1);
            Check(board.HexBoxes==0&&!board.OpenHexBox(),"Opening gift must be claimed");Check(board.ClaimGift()&&!board.ClaimGift(),"Gift claim exactly once");
            int gold=board.Gold;Check(board.OpenHexBox()&&board.Gold==gold&&board.HexBoxes==0,"Free box consumes inventory only");
            board.GrantGift();Check(board.HexBoxes==0,"Gift stays outside inventory");
            board.Spawn(1,-1,round:1,healthMultiplier:20,visualScale:10);var boss=board.Minions.FirstOrDefault();
            // Spawn may wait at the entrance. Tick releases it.
            if(boss==null){board.Tick(.1f);boss=board.Minions.First();}
            Check(boss.visualScale==10&&boss.maxHp==1000&&Math.Abs(boss.groundRadius-new MonsterStats().groundRadius)<.001f,"Boss strength and unchanged footprint");
            rules.waves.enabled=true;rules.waves.useProgression=true;rules.startingLives=10000;
            var catalog=new MonsterCatalog(new[]{new MonsterDefinition{stats=new MonsterStats{speed=3}}});
            var engine=new MatchEngine(board.Definition,new[]{false,false},rules,catalog);
            for(int i=0;i<10000&&!engine.Finished;i++)
            {
                foreach(var b in engine.Boards)
                {
                    if(b.GiftsClaimed<b.GiftsGranted&&!b.HexBoxPending)b.OpenGift();
                    if(b.HexBoxPending&&b.PendingHexPiece<0)b.StoreHexPiece(b.HexBoxChoices[0]);
                    if(b.StoredHexPieces.Count>0&&b.EquipHexPiece(0))
                    {int cell=Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece);b.PlaceHexPiece(cell);}
                }
                engine.Tick(.1f);Check(engine.Summary("v2-check").IsValid(2),"Multiplayer summary must remain valid");
            }
            Check(engine.Finished&&engine.Clock.Round==40&&engine.Summary("v2-check").completedStages,"Multiplayer stage-five completion");
            Check(engine.Boards.All(b=>b.GiftsGranted==6&&b.HexBoxes==0),"Every multiplayer board gets opening gift plus five stage gifts");
            var scheduleRules=rules.Copy();
            var slowCatalog=new MonsterCatalog(new[]{new MonsterDefinition{stats=new MonsterStats{speed=.01f}}});
            var scheduled=new MatchEngine(board.Definition,new[]{false,false},scheduleRules,slowCatalog);
            foreach(var b in scheduled.Boards){Check(b.OpenGift(),"Opening scheduled gift");b.StoreHexPiece(b.HexBoxChoices[0]);}
            for(int i=0;i<150&&scheduled.Clock.Round==0;i++)scheduled.Tick(.1f);
            Check(scheduled.Clock.Round==1&&scheduled.Clock.Phase==RoundPhase.Combat,"First attack starts after Preparation");
            for(int i=0;i<30&&scheduled.Clock.Phase==RoundPhase.Combat;i++)scheduled.Tick(.1f);
            Check(scheduled.Clock.Phase==RoundPhase.Rest&&scheduled.Boards.All(b=>b.Minions.Count>0),"Preparation starts with surviving enemies");
            for(int i=0;i<30&&scheduled.Clock.Round==1;i++)scheduled.Tick(.1f);
            Check(scheduled.Clock.Round==2&&scheduled.Boards.All(b=>b.Spawned>=2),"Next wave spawns while previous enemies remain");
            for(int i=0;i<30&&scheduled.Clock.Phase==RoundPhase.Combat;i++)scheduled.Tick(.1f);
            Check(scheduled.Clock.Phase==RoundPhase.Rest,"Preparation window for spawn pause test");
            int preparationSpawns=0;
            foreach(var b in scheduled.Boards)b.Observed+=e=>{if(e.kind=="spawn"&&scheduled.Clock.Phase==RoundPhase.Rest)preparationSpawns++;};
            scheduled.Boards[0].Spawn(555,-1,healthOverride:77,speedOverride:.01f,visualScale:10);
            Check(scheduled.Boards[0].PendingSpawns>=1&&scheduled.Boards[0].Minions.All(m=>m.id!=555),"New arrivals queue during Preparation");
            var escaping=scheduled.Boards[0].Minions[0];escaping.cell=board.Definition.Goal;escaping.position=board.Definition.Ground(board.Definition.Goal);
            int prepTarget=scheduled.Targets[0];scheduled.Tick(.1f);
            Check(scheduled.Boards[prepTarget].PendingSpawns>=1,"Portal arrivals also queue during Preparation");
            Check(preparationSpawns==0,"No admission events during Preparation");
            for(int i=0;i<30&&scheduled.Clock.Phase==RoundPhase.Rest;i++)scheduled.Tick(.1f);
            Check(scheduled.Clock.Phase==RoundPhase.Combat&&scheduled.Boards[0].Minions.Any(m=>m.id==555&&m.maxHp==77&&m.visualScale==10),"Next attack admits queued units with original stats");
            var economyCheck=new MatchEngine(board.Definition,new[]{false,false},scheduleRules,slowCatalog);
            economyCheck.Boards[0].Income=7;economyCheck.Boards[1].Income=11;
            int[] initialGold=economyCheck.Boards.Select(b=>b.Gold).ToArray();
            foreach(var b in economyCheck.Boards){b.OpenGift();b.StoreHexPiece(b.HexBoxChoices[0]);}
            economyCheck.Tick(.1f);
            Check(economyCheck.Clock.Phase==RoundPhase.Rest&&economyCheck.Boards[0].Gold==initialGold[0]+7&&economyCheck.Boards[1].Gold==initialGold[1]+11,"Income paid to each player at opening Preparation");
            Check(economyCheck.Summary("income-animation").players[0].incomePayments==1&&economyCheck.Summary("income-animation").players[0].lastIncomePayment==7,"Payout confirmation carries exact amount for income animation");
            economyCheck.Tick(.1f);Check(economyCheck.Boards[0].Gold==initialGold[0]+7,"Preparation income paid only once");
            for(int i=0;i<150&&economyCheck.Clock.Round==0;i++)economyCheck.Tick(.1f);
            Check(economyCheck.Boards[0].Gold==initialGold[0]+7,"No extra income at attack start");
            economyCheck.Boards[0].Income+=3;
            for(int i=0;i<30&&economyCheck.Clock.Phase==RoundPhase.Combat;i++)economyCheck.Tick(.1f);
            Check(economyCheck.Clock.Phase==RoundPhase.Rest&&economyCheck.Boards[0].Gold==initialGold[0]+17,"Next Preparation pays updated passive income");
            Check(economyCheck.Boards[0].IncomePayments==2&&economyCheck.Boards[0].LastIncomePayment==10,"Next payout updates animation sequence once");
            economyCheck.Boards[0].AddIncome(0);Check(economyCheck.Boards[0].IncomePayments==2,"Zero income produces no coin animation");
            var immortalRules=new MatchRules{keepBotsAliveForTesting=true,buildSeconds=1,rotationSeconds=1,combatSeconds=10,botThinkSeconds=1000,startingGold=1000};
            var immortal=new MatchEngine(board.Definition,new[]{false,true},immortalRules);
            immortal.Boards[1].Lives=0;immortal.Tick(.1f);
            Check(!immortal.Finished&&!immortal.Boards[1].Eliminated&&immortal.Boards[1].Lives==0,"Bot remains alive at zero");
            typeof(BoardSimulation).GetProperty("IgnoreZeroLives").SetValue(immortal.Boards[1],false);
            immortal.Tick(.1f);Check(immortal.Boards[1].IgnoreZeroLives&&!immortal.Boards[1].Eliminated,"Per-board protection restored from test rules");
            immortal.Boards[1].Eliminate();Check(!immortal.Boards[1].Eliminated,"Direct elimination cannot kill a protected bot");
            Check(immortal.Execute(1,new PlayerCommand{kind=CommandKind.Refresh}),"Zero-life bot can still buy");
            immortal.Clock.Advance(2);
            Check(immortal.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="orc"}),"Zero-life bot remains a valid target");
            Check(immortal.Summary("immortal-bots").IsValid(2),"Zero-life bot summary remains valid");
            var speedSummary=immortal.Summary("shared-speed");
            foreach(int speed in new[]{1,2,4,8}){speedSummary.simulationSpeed=speed;Check(speedSummary.IsValid(2),"Shared testing speed accepted");}
            speedSummary.simulationSpeed=3;Check(!speedSummary.IsValid(2),"Invalid testing speed rejected");
            immortal.Boards[1].Lives=1;
            immortal.Boards[1].Spawn(999,0,round:1,healthOverride:1000,speedOverride:10);
            for(int i=0;i<200&&immortal.Boards[1].Lives>0;i++)immortal.Tick(.1f);
            Check(immortal.Boards[1].Lives==0&&!immortal.Boards[1].Eliminated&&!immortal.Finished,"A real lethal enemy leak leaves the bot active");
            immortal.Boards[0].Lives=0;immortal.Tick(.1f);Check(immortal.Boards[0].Eliminated,"Human elimination unchanged");
            var mortal=new MatchEngine(board.Definition,new[]{false,true},new MatchRules());
            mortal.Boards[1].Lives=0;mortal.Tick(.1f);Check(mortal.Boards[1].Eliminated,"Testing rule can be disabled");
            var relay=new MatchEngine(board.Definition,new[]{false,false,false},new MatchRules{buildSeconds=1,rotationSeconds=1});
            relay.Clock.Advance(2);foreach(var b in relay.Boards)b.WaveTimer=100000;
            var travellingBoss=relay.Boards[0].Spawn(999,-1,monsterId:"orc",round:3,healthOverride:1000,speedOverride:10,visualScale:10);
            travellingBoss.hp=350;travellingBoss.killGold=8;travellingBoss.leakDamage=3;travellingBoss.cell=board.Definition.Goal;travellingBoss.position=board.Definition.Ground(board.Definition.Goal);
            int recipient=relay.Targets[0],lives=relay.Boards[0].Lives;
            relay.Tick(.1f);
            var carried=relay.Boards[recipient].Minions.Single();
            Check(relay.Boards[0].Lives==lives-3&&relay.Boards[0].Minions.Count==0,"Portal escape costs lives and removes source unit");
            Check(carried.hp==350&&carried.maxHp==1000&&carried.visualScale==10&&carried.spawnRound==3&&carried.killGold==8&&carried.leakDamage==3,"Boss carries current health, scale and rewards through portal");
            Check(relay.Boards.All(b=>b.RecentKills.Count==0),"Portal escapes create no death or gold effects");
            int nextRecipient=relay.Targets[recipient];carried.cell=board.Definition.Goal;carried.position=board.Definition.Ground(board.Definition.Goal);relay.Tick(.1f);
            var twiceCarried=relay.Boards[nextRecipient].Minions.Single();Check(relay.Boards.Sum(b=>b.Minions.Count)==1&&twiceCarried.hp==350,"Further portal travel never duplicates a unit");
            int beforeKill=relay.Boards[nextRecipient].Gold;
            var damage=typeof(BoardSimulation).GetMethod("Damage",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            damage.Invoke(relay.Boards[nextRecipient],new object[]{twiceCarried,400,0,null});
            Check(relay.Boards[nextRecipient].Gold==beforeKill+8&&relay.Boards[nextRecipient].RecentKills.Count==1&&relay.Boards[nextRecipient].RecentKills[0].size==10,"Actual kill pays once and emits boss-sized death feedback");
            damage.Invoke(relay.Boards[nextRecipient],new object[]{twiceCarried,400,0,null});Check(relay.Boards[nextRecipient].Gold==beforeKill+8&&relay.Boards[nextRecipient].RecentKills.Count==1,"Repeat hit cannot duplicate kill rewards");
            relay.Clock.Advance(2);Check(relay.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="orc"}),"Accepted purchase");
            Check(relay.Boards[0].SummonPurchases==1&&relay.Summary("feedback").players[0].lastPurchasedMonster=="orc","Accepted purchase feedback reaches shared summary");
            Check(!relay.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=-1})&&relay.Boards[0].SummonPurchases==1,"Rejected purchase produces no feedback");
            var safeMatch=new MatchEngine(board.Definition,new[]{false,true},new MatchRules{keepPlayersAliveForTesting=true,buildSeconds=1,rotationSeconds=1,startingLives=1,botThinkSeconds=1000});
            safeMatch.Clock.Advance(2);foreach(var b in safeMatch.Boards)b.WaveTimer=100000;
            var humanLeak=safeMatch.Boards[0].Spawn(900,-1);humanLeak.cell=board.Definition.Goal;humanLeak.position=board.Definition.Ground(board.Definition.Goal);
            safeMatch.Tick(.1f);safeMatch.Boards[1].Lives=0;safeMatch.Tick(.1f);
            Check(safeMatch.Boards.All(b=>b.Lives==0&&!b.Eliminated&&b.IgnoreZeroLives)&&!safeMatch.Finished,"Human and bot keep playing at zero during testing");
            Check(safeMatch.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),"Zero-life human can still shop");
            safeMatch.Boards[0].Eliminate();Check(!safeMatch.Boards[0].Eliminated,"Testing human ignores direct elimination");
            Console.WriteLine("PASS: stage sequence, scheduled overlapping waves, five portals, no sixth stage, config copies, direct gifts, inventory, boss footprint, zero-life bots, normal human elimination, Preparation income, boss portal carryover, kill rewards, purchase confirmation.");return 0;
        }
        catch(Exception error){Console.WriteLine(error);return 1;}
    }
}




