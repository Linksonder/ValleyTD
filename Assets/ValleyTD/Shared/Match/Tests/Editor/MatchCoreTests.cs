using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ValleyTD.Monsters;

namespace ValleyTD.Match.Tests
{
    public sealed class MatchCoreTests
    {
        private static BoardDefinition Board()
        {
            var cells=Enumerable.Range(0,8).SelectMany(x=>Enumerable.Range(0,6).Select(y=>new BoardDefinition.Cell
            {x=x,y=y,height=1f,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3f))})).ToArray();
            return new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(7,5));
        }
        private static int PlaceBox(MatchEngine game,int player)
        {
            var b=game.Boards[player];Assert.That(game.Execute(player,new PlayerCommand{kind=CommandKind.OpenHexBox}),Is.True);
            int variant=b.HexBoxChoices.First(b.HasHexPiecePlacement);
            Assert.That(game.Execute(player,new PlayerCommand{kind=CommandKind.ChooseHexPiece,offer=variant}),Is.True);
            int cell=Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece);var at=b.Definition.Cells[cell];
            Assert.That(game.Execute(player,new PlayerCommand{kind=CommandKind.PlaceHexPiece,x=at.x,y=at.y}),Is.True);
            return cell;
        }
        private static MatchRules Fast()=>new MatchRules{openingFreeRaises=0,startingGold=30,seed=91,buildSeconds=1,rotationSeconds=.2f,combatSeconds=2,restSeconds=.6f,tickSeconds=.05f,waveInterval=.4f,botThinkSeconds=.2f,roundIncome=10};
        [Test]
        public void HostRejectsDirectUpgradeWithoutSpendingOrChangingCards()
        {
            var map=Board();int cell=map.Index(1,1);map.Cells[cell].height=2;
            var rules=Fast();rules.startingGold=100;var game=new MatchEngine(map,new[]{false,false},rules);var b=game.Boards[0];
            int offer=Array.FindIndex(b.Offers,o=>o==OfferKind.JusticarWatchtower);Assert.That(b.Buy(offer,cell),Is.True);
            int gold=b.Gold;var sold=(bool[])b.Sold.Clone();
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Upgrade,x=1,y=1}),Is.False);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.Sold,Is.EqualTo(sold));Assert.That(b.TowerLevels[cell],Is.EqualTo(1));
        }
        [Test]
        public void DisabledUpgradesRejectEvenPartialShardsAndInvalidCells()
        {
            var map=Board();int cell=map.Index(1,1);map.Cells[cell].height=2;
            var b=new BoardSimulation(map,Fast(),1);int offer=Array.FindIndex(b.Offers,o=>o==OfferKind.JusticarWatchtower);Assert.That(b.Buy(offer,cell),Is.True);
            b.TowerShards[cell]=1;int gold=b.Gold;
            Assert.That(b.UpgradePrice(cell),Is.EqualTo(-1));Assert.That(b.Upgrade(cell),Is.False);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.TowerShards[cell],Is.EqualTo(1));
            Assert.That(b.Upgrade(-1),Is.False);Assert.That(b.Upgrade(map.Spawn),Is.False);
        }
        [Test]
        public void SendingCountdownIncludesPortalTimeAndMatchupIsKnownDuringRest()
        {
            var rules=Fast();var game=new MatchEngine(Board(),new[]{false,false,false},rules);
            Assert.That(game.Summary("test").secondsUntilSummon,Is.EqualTo(rules.buildSeconds+rules.rotationSeconds).Within(.001f));
            while(game.Clock.Phase!=RoundPhase.PortalRotation)game.Tick(.05f);
            Assert.That(game.Summary("test").secondsUntilSummon,Is.EqualTo(game.Clock.Remaining).Within(.001f));
            EnterCombat(game);Assert.That(game.Summary("test").secondsUntilSummon,Is.Zero);
            while(game.Clock.Phase!=RoundPhase.Rest)game.Tick(.05f);
            var preview=(int[])game.Targets.Clone();Assert.That(preview.All(i=>i>=0),Is.True);
            Assert.That(game.Summary("test").secondsUntilSummon,Is.EqualTo(game.Clock.Remaining+rules.rotationSeconds).Within(.001f));
            while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);
            Assert.That(game.Targets,Is.EqualTo(preview),"Rest preview must be the next Fight matchup");
        }
        [Test]
        public void FreeHexBoxReplacesStarterHexCards()
        {
            var rules=Fast();var game=new MatchEngine(Board(),new[]{false,false},rules);var b=game.Boards[0];int gold=b.Gold;
            PlaceBox(game,0);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.HexBoxesOpened,Is.EqualTo(1));
            Assert.That(b.OpeningRaisesRemaining,Is.Zero);Assert.That(b.Offers,Has.No.Member(OfferKind.RaiseHex));
            Assert.That(game.Boards[1].HexBoxesOpened,Is.Zero);Assert.That(b.Distances[b.Definition.Spawn],Is.GreaterThanOrEqualTo(0));
        }
        [Test]
        public void InvalidFreePlacementDoesNotConsumeCardOrGold()
        {
            var b=new BoardSimulation(Board(),Fast(),1);int gold=b.Gold;
            b.ClaimGift();b.OpenHexBox();b.ChooseHexPiece(b.HexBoxChoices.First(b.HasHexPiecePlacement));
            Assert.That(b.PlaceHexPiece(b.Definition.Spawn),Is.False);Assert.That(b.PlaceHexPiece(b.Definition.Goal),Is.False);
            Assert.That(b.HexBoxPending,Is.True);Assert.That(b.Gold,Is.EqualTo(gold));
        }
        [Test]
        public void BotsPlaceTheirFreePieceWithoutSpendingGold()
        {
            var rules=Fast();rules.buildSeconds=20;var game=new MatchEngine(Board(),new[]{true,false},rules);
            for(int n=0;n<100&&(game.Boards[0].HexBoxesOpened==0||game.Boards[0].HexBoxPending);n++)game.Tick(.05f);
            Assert.That(game.Boards[0].HexBoxesOpened,Is.EqualTo(1));Assert.That(game.Boards[0].HexBoxPending,Is.False);
            Assert.That(game.Boards[0].Gold,Is.EqualTo(rules.startingGold));
        }
        [Test]
        public void DefaultOpeningIsConsistentForNewAndDeserializedRules()
        {
            var fresh=new MatchRules();var loaded=JsonUtility.FromJson<MatchRules>("{}");
            Assert.That(fresh.startingGold,Is.EqualTo(60));Assert.That(fresh.buildSeconds,Is.EqualTo(60));
            Assert.That(loaded.startingGold,Is.EqualTo(60));Assert.That(loaded.buildSeconds,Is.EqualTo(60));
        }
        [Test]
        public void RetainedLegacyOpeningMigratesBeforeANewMatch()
        {
            var rules=JsonUtility.FromJson<MatchRules>("{\"startingGold\":30,\"buildSeconds\":20}");rules.UpgradeLegacyOpening();
            var game=new MatchEngine(Board(),new[]{false,false},rules);
            Assert.That(game.Boards[0].Gold,Is.EqualTo(60));Assert.That(game.Clock.Remaining,Is.EqualTo(60));
        }
        [Test]
        public void LegacyOpeningMigrationPreservesCustomScenarios()
        {
            var rules=new MatchRules{startingGold=30,buildSeconds=10};rules.UpgradeLegacyOpening();
            Assert.That(rules.startingGold,Is.EqualTo(30));Assert.That(rules.buildSeconds,Is.EqualTo(10));
        }
        [Test]
        public void SoloSummonsOnlyDuringCombatWithoutIncomeGrowth()
        {
            var game=new MatchEngine(Board(),new[]{false},Fast());
            Assert.That(game.Summary("test").CanSummon,Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            EnterCombat(game);int gold=game.Boards[0].Gold;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.True);game.Tick(.05f);
            Assert.That(game.Boards[0].Gold,Is.EqualTo(gold-game.Rules.summonPrice));
            Assert.That(game.Boards[0].Income,Is.EqualTo(game.Rules.roundIncome));
            Assert.That(Sent(game,0,0).Length,Is.EqualTo(1));
        }
        [Test]
        public void RepeatableMonsterPurchasesDispatchInOrderNextTick()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast(),MixedCatalog());EnterCombat(game);int target=game.Targets[0];
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="skeleton",count=2}),Is.True);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="orc"}),Is.True);game.Tick(.05f);
            Assert.That(Sent(game,target,0).Select(m=>m.monsterId),Is.EqualTo(new[]{"skeleton","skeleton","orc"}));
            Assert.That(game.Boards[0].Queued,Is.Zero);
        }
        [Test]
        public void PortalAllowsTerrainTowersAndRefreshButRejectsSummons()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());
            while(game.Clock.Phase!=RoundPhase.PortalRotation)game.Tick(.05f);
            var board=game.Boards[0];int gold=board.Gold;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            Assert.That(game.Summary("test").CanSummon,Is.False);
            Assert.That(game.CanBuild&&game.Summary("test").CanBuild,Is.True);
            int cell=PlaceBox(game,0);var target=board.Definition.Cells[cell];
            int tower=Array.FindIndex(board.Offers,o=>o==OfferKind.JusticarWatchtower);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=tower,x=target.x,y=target.y}),Is.True);
            Assert.That(board.Towers[cell],Is.True);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),Is.True);
            Assert.That(board.Gold,Is.EqualTo(gold-game.Rules.towerPrice-game.Rules.refreshPrice));
            Assert.That(board.Queued,Is.Zero);
        }
        [Test]
        public void CombatEntranceQueueOvertakesDefaultCreaturesWithoutLosingThem()
        {
            var board=new BoardSimulation(Board(),Fast(),1,MixedCatalog());
            for(int i=1;i<=50;i++)board.Spawn(i,-1);
            Assert.That(board.PendingSpawns,Is.GreaterThan(0));
            board.Spawn(100,0,1,"skeleton",1,true);
            Assert.That(board.PendingCreatures.First().id,Is.EqualTo(100));
            Assert.That(board.Minions.Count+board.PendingSpawns,Is.EqualTo(51));
        }
        private static MonsterCatalog MixedCatalog()
        {
            var orc=new MonsterDefinition();var skeleton=new MonsterDefinition{id="skeleton",displayName="Skeleton"};
            orc.multiplayer.enabled=skeleton.multiplayer.enabled=true;
            orc.multiplayer.incomeGain=skeleton.multiplayer.incomeGain=1;
            skeleton.stats.health=30;skeleton.stats.speed=1.15f;skeleton.stats.killGold=4;skeleton.stats.leakDamage=2;
            skeleton.stats.healthGrowthPerWave=.2f;skeleton.stats.speedGrowthPerWave=.1f;
            return new MonsterCatalog(new[]{skeleton,orc});
        }
        [Test]
        public void CatalogTypesSpawnWithOwnStatsAndKeepLiveStatsAcrossRounds()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast(),MixedCatalog());
            while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);
            game.Tick(.45f);
            var first=game.Boards[0].Minions.First(m=>m.monsterId=="skeleton");
            Assert.That(first.maxHp,Is.EqualTo(30));Assert.That(first.speed,Is.EqualTo(1.15f));
            Assert.That(game.Boards[0].Minions.Select(m=>m.monsterId),Does.Contain("orc"));
            Assert.That(game.Boards[1].Minions.Select(m=>m.monsterId),Is.EqualTo(game.Boards[0].Minions.Select(m=>m.monsterId)));
            while(game.Clock.Round<2)game.Tick(.05f);
            Assert.That(first.maxHp,Is.EqualTo(30));Assert.That(first.speed,Is.EqualTo(1.15f));
            game.Boards[0].Spawn(1000,-1,1f,"skeleton",2);
            var next=game.Boards[0].Minions.Last();
            Assert.That(next.maxHp,Is.EqualTo(36));Assert.That(next.speed,Is.EqualTo(1.265f).Within(.0001f));
            Assert.Throws<ArgumentException>(()=>game.Boards[0].Spawn(999,-1,1f,"missing"));
        }
        [Test]
        public void CatalogRewardsLeaksAndRecycledMinionsUseTheirOwnType()
        {
            var definition=Board();var tower=definition.Cells[definition.Index(1,0)];tower.height=2;tower.tower=true;
            var board=new BoardSimulation(definition,Fast(),1,MixedCatalog());
            board.Spawn(1,-1,1f,"skeleton");var skeleton=board.Minions[0];skeleton.hp=1;
            int gold=board.Gold;board.Tick(.1f);
            Assert.That(board.Gold,Is.EqualTo(gold+4));Assert.That(board.Minions,Is.Empty);
            board.Spawn(2,-1,1f,"orc");var orc=board.Minions[0];
            Assert.That(ReferenceEquals(skeleton,orc),Is.True);
            Assert.That(orc.monsterId,Is.EqualTo("orc"));Assert.That(orc.killGold,Is.EqualTo(1));Assert.That(orc.leakDamage,Is.EqualTo(1));
            orc.hp=0;board.Tick(.1f);board.Spawn(3,-1,1f,"skeleton");
            var leak=board.Minions[0];leak.cell=definition.Goal;leak.next=-1;leak.position=definition.Ground(definition.Goal);
            int lives=board.Lives;gold=board.Gold;board.Tick(.1f);
            Assert.That(board.Lives,Is.EqualTo(lives-2));Assert.That(board.Gold,Is.EqualTo(gold));
        }
        [TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)][TestCase(6)][TestCase(7)][TestCase(8)]
        public void EveryRotationIsOneClosedRingAndReproducible(int players)
        {
            var first=new PortalRingPlanner(71);var second=new PortalRingPlanner(71);int[] previous=null;
            for(int round=0;round<60;round++)
            {
                int[] links=first.Next(players);Assert.That(PortalRingPlanner.IsSingleRing(links),Is.True);Assert.That(links,Is.EqualTo(second.Next(players)));
                if(players==3&&previous!=null)Assert.That(links.Where((p,i)=>p==previous[i]),Is.Empty);
                previous=links;
            }
        }
        [Test]
        public void RingValidatorRejectsSubcyclesAndSelfLinks()
        {
            Assert.That(PortalRingPlanner.IsSingleRing(new[]{1,0,3,2}),Is.False);
            Assert.That(PortalRingPlanner.IsSingleRing(new[]{0,2,1}),Is.False);
            Assert.That(PortalRingPlanner.IsSingleRing(new[]{1,2,3,0}),Is.True);
        }
        [Test]
        public void GapStopsSpawnsButNotMovementAndZeroLivesEliminatesBoard()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());
            while(game.Clock.Phase!=RoundPhase.Rest)game.Tick(.05f);
            int count=game.TotalSpawned;var positions=game.Boards.SelectMany(b=>b.Minions).ToDictionary(m=>m.id,m=>m.position);
            game.Tick(.05f);Assert.That(game.TotalSpawned,Is.EqualTo(count));
            Assert.That(game.Boards.SelectMany(b=>b.Minions).Any(m=>positions.TryGetValue(m.id,out var p)&&(m.position-p).sqrMagnitude>0),Is.True);
            game.Boards[0].Lives=0;for(int i=0;i<120;i++)game.Tick(.05f);
            Assert.That(game.Boards[0].Lives,Is.Zero);Assert.That(game.Boards[0].Eliminated,Is.True);Assert.That(game.Boards[0].Minions,Is.Empty);
        }
        [Test]
        public void TerrainEditsProtectEndpointsAndOccupiedCellsAndRebuildSharedRoutes()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());var board=game.Boards[0];board.Spawn(1,1);board.Tick(.05f);
            Assert.That(board.CanRaise(board.Definition.Spawn),Is.False);Assert.That(board.CanRaise(board.Definition.Goal),Is.False);Assert.That(board.CanRaise(board.Minions[0].next),Is.False);
            PlaceBox(game,0);
            Assert.That(board.RouteRevision,Is.EqualTo(1));Assert.That(board.Distances[board.Definition.Spawn],Is.GreaterThanOrEqualTo(0));Assert.That(board.Gold,Is.EqualTo(30));
        }
        [Test]
        public void SummonsUseCurrentPortalAndAlreadySpawnedMinionsStayOnTheirBoard()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());int defender=game.Targets[0];EnterCombat(game);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=1}),Is.True);
            while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);
            game.Tick(.05f);var minion=game.Boards[defender].Minions.First(m=>m.attacker==0);var owner=minion.attacker;
            while(game.Clock.Round<2)game.Tick(.05f);
            Assert.That(game.Targets[0],Is.Not.EqualTo(defender));Assert.That(game.Boards[defender].Minions,Does.Contain(minion));Assert.That(minion.attacker,Is.EqualTo(owner));
        }
        [Test]
        public void EightBotRunsRepeatTheSameDecisions()
        {
            var a=new MatchEngine(Board(),Enumerable.Repeat(true,8).ToArray(),Fast());var b=new MatchEngine(Board(),Enumerable.Repeat(true,8).ToArray(),Fast());
            for(int tick=0;tick<600;tick++){a.Tick(.05f);b.Tick(.05f);}
            Assert.That(a.TotalSpawned,Is.EqualTo(b.TotalSpawned));Assert.That(a.Targets,Is.EqualTo(b.Targets));
            for(int i=0;i<8;i++){Assert.That(a.Boards[i].Heights,Is.EqualTo(b.Boards[i].Heights));Assert.That(a.Boards[i].Gold,Is.EqualTo(b.Boards[i].Gold));}
        }
        [Test]
        public void CombatAllowsTerrainTowersAndRefreshWithNormalCostsAndRouteProtection()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());
            while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);
            var board=game.Boards[0];int gold=board.Gold;
            Assert.That(game.CanBuild&&game.Summary("test").CanBuild,Is.True);
            Assert.That(board.CanRaise(board.Definition.Spawn),Is.False);
            int cell=PlaceBox(game,0);var target=board.Definition.Cells[cell];
            int tower=Array.FindIndex(board.Offers,o=>o==OfferKind.JusticarWatchtower);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=tower,x=target.x,y=target.y}),Is.True);
            Assert.That(board.Towers[cell],Is.True);Assert.That(board.Distances[board.Definition.Spawn],Is.GreaterThanOrEqualTo(0));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),Is.True);
            Assert.That(board.Gold,Is.EqualTo(gold-game.Rules.towerPrice-game.Rules.refreshPrice));
            while(game.Clock.Phase!=RoundPhase.PortalRotation)game.Tick(.05f);
            Assert.That(game.CanBuild&&game.Summary("test").CanBuild,Is.True);
        }
        [Test]
        public void WildfangOfferPurchasesItsOwnTowerKindForTowerPrice()
        {
            var definition=Board();definition.Cells[definition.Index(1,1)].height=2;
            var game=new MatchEngine(definition,new[]{false,false},Fast());var board=game.Boards[0];
            Assert.That(board.Offers,Does.Contain(OfferKind.JusticarWatchtower));Assert.That(board.Offers,Has.No.Member(OfferKind.RaiseHex));
            int offer=Array.FindIndex(board.Offers,o=>o==OfferKind.WildfangTower);Assert.That(offer,Is.GreaterThanOrEqualTo(0));
            int gold=board.Gold;Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=1,y=1}),Is.True);
            Assert.That(board.Towers[definition.Index(1,1)],Is.True);Assert.That(board.TowerKinds[definition.Index(1,1)],Is.EqualTo(TowerKind.Wildfang));
            Assert.That(board.Gold,Is.EqualTo(gold-game.Rules.towerPrice));Assert.That(board.Sold[offer],Is.True);
        }
        [Test]
        public void WildfangDealsTenDamageAndFiresAgainAfterPointFourSeconds()
        {
            var definition=Board();int cell=definition.Index(1,1);definition.Cells[cell].tower=true;definition.Cells[cell].height=2;definition.Cells[cell].towerKind=TowerKind.Wildfang;
            var board=new BoardSimulation(definition,Fast(),1);board.Spawn(1,0);board.Tick(.1f);
            Assert.That(board.Minions[0].hp,Is.EqualTo(40));
            for(int i=0;i<3;i++)board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(40));
            board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(30));
            Assert.That(board.Shots[0].id,Is.Not.EqualTo(board.Shots[1].id));
        }
        [Test]
        public void RunekeeperIsOfferedAndKeepsItsKindAndLaserDamage()
        {
            var definition=Board();int cell=definition.Index(1,1);definition.Cells[cell].height=2;
            var game=new MatchEngine(definition,new[]{false,false},Fast());var board=game.Boards[0];
            int offer=Array.FindIndex(board.Offers,o=>o==OfferKind.RunekeeperTower);
            Assert.That(offer,Is.GreaterThanOrEqualTo(0));Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=1,y=1}),Is.True);
            Assert.That(board.TowerKinds[cell],Is.EqualTo(TowerKind.Runekeeper));Assert.That(board.Gold,Is.EqualTo(20));
            board.Spawn(1,1);board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(44));Assert.That(board.BeamTargets[cell],Is.EqualTo(1));Assert.That(board.Shots,Is.Empty);
            Assert.That(board.BeamEnds[cell].y,Is.EqualTo(board.Minions[0].position.y+.3f).Within(.001f));
            for(int i=0;i<9;i++)board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(26));
            board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(20));
        }
        [Test]
        public void RoundsCompoundOrcHealthSpeedAndWaveNumbersWithoutChangingExistingOrcs()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());SimMinion original=null;int previousWave=0;
            for(int round=1;round<=3;round++)
            {
                int spawned=game.Boards[0].Spawned;
                while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.01f);
                var orc=game.Boards[0].Minions.Last();float multiplier=Mathf.Pow(1.15f,round-1);
                Assert.That(orc.maxHp,Is.EqualTo(Mathf.RoundToInt(50*multiplier)));Assert.That(orc.speed,Is.EqualTo(.9f*multiplier).Within(.0001f));
                if(original==null)original=orc;
                Assert.That(original.maxHp,Is.EqualTo(50));Assert.That(original.speed,Is.EqualTo(.9f));
                while(game.Clock.Phase==RoundPhase.Combat)game.Tick(.01f);
                int wave=game.Boards[0].Spawned-spawned;if(round>1)Assert.That(wave,Is.GreaterThan(previousWave));previousWave=wave;
            }
        }
        [Test]
        public void ReusedMinionsResetTheirRoundStatsAndSummonsReceiveCurrentRoundStats()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());var board=game.Boards[0];
            board.Spawn(500,0,1.15f);var pooled=board.Minions.Last();pooled.hp=0;board.Tick(.01f);board.Spawn(501,0);
            Assert.That(board.Minions.Last(),Is.SameAs(pooled));Assert.That(pooled.hp,Is.EqualTo(50));Assert.That(pooled.speed,Is.EqualTo(.9f));
            while(game.Clock.Round<2||game.Clock.Phase!=RoundPhase.Combat)game.Tick(.01f);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=1}),Is.True);game.Tick(.01f);
            var summon=game.Boards[game.Targets[0]].Minions.Last(m=>m.attacker==0);
            Assert.That(summon.maxHp,Is.EqualTo(58));Assert.That(summon.speed,Is.EqualTo(.9f*1.15f).Within(.0001f));
        }
        [Test]
        public void LaserLocksItsTargetStopsOutOfRangeAndRewardsOneKill()
        {
            var definition=Board();int cell=definition.Index(1,1);definition.Cells[cell].height=2;definition.Cells[cell].tower=true;definition.Cells[cell].towerKind=TowerKind.Runekeeper;
            var board=new BoardSimulation(definition,Fast(),1);board.Spawn(1,0);var target=board.Minions[0];target.speed=0;board.Tick(.1f);
            Assert.That(target.hp,Is.EqualTo(44));Assert.That(board.BeamTargets[cell],Is.EqualTo(1));
            board.Spawn(2,0);var other=board.Minions[1];other.speed=0;other.position=definition.Cells[cell].position+Vector3.up;
            board.Tick(.1f);Assert.That(board.BeamTargets[cell],Is.EqualTo(1));Assert.That(target.hp,Is.EqualTo(44));Assert.That(other.hp,Is.EqualTo(50));
            target.position=new Vector3(100,1,100);other.position=new Vector3(100,1,100);board.Tick(.1f);
            Assert.That(board.BeamTargets[cell],Is.Zero);Assert.That(target.hp,Is.EqualTo(44));
            target.position=definition.Ground(definition.Spawn);target.hp=2;int gold=board.Gold;board.Tick(.1f);
            Assert.That(board.Gold,Is.EqualTo(gold+1));Assert.That(board.BeamTargets[cell],Is.Zero);Assert.That(board.Shots,Is.Empty);
        }
        private static void EnterCombat(MatchEngine game)
        {
            for(int n=0;n<200&&game.Clock.Phase!=RoundPhase.Combat;n++)game.Tick(.05f);
            Assert.That(game.Clock.Phase,Is.EqualTo(RoundPhase.Combat));
        }
        private static SimMinion[] Sent(MatchEngine game,int target,int attacker)=>game.Boards[target].Minions
            .Concat(game.Boards[target].PendingCreatures).Where(m=>m.attacker==attacker).OrderBy(m=>m.id).ToArray();
        private static void LethalLeak(MatchEngine game,int boardId,int id)
        {
            var board=game.Boards[boardId];board.Lives=1;board.Spawn(id,-1);
            var m=board.Minions.First(x=>x.id==id);m.cell=board.Definition.Goal;m.next=-1;m.position=board.Definition.Ground(board.Definition.Goal);
        }
        [Test]
        public void CombatPurchasesIncreaseIncomeForNextFightAndBuildRestRejectUnits()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());var b=game.Boards[0];
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);Assert.That(b.Gold,Is.EqualTo(30));
            EnterCombat(game);Assert.That(b.Gold,Is.EqualTo(40));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=2}),Is.True);
            Assert.That(b.Gold,Is.EqualTo(34));Assert.That(b.Income,Is.EqualTo(12));
            while(game.Clock.Phase==RoundPhase.Combat)game.Tick(.05f);
            Assert.That(game.Summary("test").CanSummon,Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            Assert.That(b.Gold,Is.EqualTo(34));EnterCombat(game);Assert.That(b.Gold,Is.EqualTo(46));
            game.Tick(.05f);Assert.That(b.Gold,Is.EqualTo(46));
        }
        [Test]
        public void FightBatchDispatchesNextTickWithoutRepeating()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());EnterCombat(game);int target=game.Targets[0];
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=4}),Is.True);game.Tick(.05f);
            Assert.That(Sent(game,target,0).Length,Is.EqualTo(4));Assert.That(game.Boards[0].Queued,Is.Zero);
            while(game.Clock.Phase==RoundPhase.Combat)game.Tick(.05f);EnterCombat(game);
            Assert.That(Sent(game,target,0).Length,Is.EqualTo(4));
        }
        [Test]
        public void TwoHundredCombatPurchasesAreNotLostAtTheCrowdedEntrance()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());EnterCombat(game);var board=game.Boards[0];board.Gold=1000;
            for(int n=0;n<10;n++)Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=20}),Is.True);
            game.Tick(.05f);Assert.That(board.Queued,Is.Zero);Assert.That(Sent(game,1,0).Length,Is.EqualTo(200));
        }
        [Test]
        public void CatalogPriceEnabledFlagAndIncomeAreHostValidated()
        {
            var orc=new MonsterDefinition();orc.multiplayer.enabled=true;orc.multiplayer.price=7;orc.multiplayer.incomeGain=4;
            var disabled=new MonsterDefinition{id="skeleton",displayName="Skeleton"};
            var game=new MatchEngine(Board(),new[]{false,false},Fast(),new MonsterCatalog(new[]{orc,disabled}));EnterCombat(game);var b=game.Boards[0];b.Gold=30;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="skeleton"}),Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="missing"}),Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=5}),Is.False);
            Assert.That(b.Gold,Is.EqualTo(30));Assert.That(b.Income,Is.EqualTo(10));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=2}),Is.True);
            Assert.That(b.Gold,Is.EqualTo(16));Assert.That(b.Income,Is.EqualTo(18));
            b.Income=int.MaxValue;Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            Assert.That(b.Gold,Is.EqualTo(16));
        }
        [Test]
        public void SameTickLastDeathsDrawAndFreezeAllGameplay()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());
            LethalLeak(game,0,1001);LethalLeak(game,1,1002);game.Tick(.05f);
            Assert.That(game.Finished,Is.True);Assert.That(game.Winner,Is.EqualTo(-1));
            Assert.That(game.Boards.All(b=>b.Eliminated&&b.Lives==0&&b.Minions.Count==0&&b.PendingSpawns==0),Is.True);
            var before=JsonUtility.ToJson(game.Summary("test"));game.Tick(50);
            Assert.That(JsonUtility.ToJson(game.Summary("test")),Is.EqualTo(before));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),Is.False);
            Assert.That(game.Summary("test").IsValid(2),Is.True);
        }
        [TestCase(0)][TestCase(1)]
        public void WinnerDoesNotDependOnBoardProcessingOrder(int survivor)
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());LethalLeak(game,1-survivor,1001);game.Tick(.05f);
            Assert.That(game.Finished,Is.True);Assert.That(game.Winner,Is.EqualTo(survivor));
            Assert.That(game.Summary("test").CanBuild||game.Summary("test").CanSummon,Is.False);
        }
        [Test]
        public void EliminatedAttackerKeepsPaidAttacksButLosesCommandsIncomeAndOwnCreatures()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false,false},Fast());int target=game.Targets[0];
            EnterCombat(game);game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=3});
            LethalLeak(game,0,1001);game.Tick(.05f);var b=game.Boards[0];int gold=b.Gold,spawned=b.Spawned;
            Assert.That(b.Eliminated,Is.True);Assert.That(game.Finished,Is.False);
            foreach(var kind in new[]{CommandKind.Buy,CommandKind.Refresh,CommandKind.Summon})
                Assert.That(game.Execute(0,new PlayerCommand{kind=kind}),Is.False);
            while(game.Clock.Phase==RoundPhase.Combat)game.Tick(.05f);
            Assert.That(Sent(game,target,0).Length,Is.EqualTo(3));Assert.That(b.Queued,Is.Zero);
            EnterCombat(game);Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.Spawned,Is.EqualTo(spawned));
            Assert.That(b.Minions,Is.Empty);Assert.That(b.PendingSpawns,Is.Zero);
        }
        [Test]
        public void DeadTargetsExpireWithoutRefundAndSurvivorRingRebuildsInRest()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false,false},Fast());int target=game.Targets[0];
            EnterCombat(game);game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=3});
            LethalLeak(game,target,1001);game.Tick(.05f);int count=game.Boards[target].Spawned,gold=game.Boards[0].Gold;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            Assert.That(game.Boards[0].Gold,Is.EqualTo(gold));
            while(game.Clock.Phase==RoundPhase.Combat)game.Tick(.05f);
            Assert.That(game.Boards[0].Queued,Is.Zero);Assert.That(game.Boards[target].Spawned,Is.EqualTo(count));
            Assert.That(game.Targets[target],Is.EqualTo(-1));Assert.That(game.Targets[0],Is.Not.EqualTo(target));
            Assert.That(game.Summary("test").IsValid(4),Is.True);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
        }
        [Test]
        public void OnlyCombatPurchaseUsesDisplayedTargetAcrossPortalRotation()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());
            while(game.Clock.Phase!=RoundPhase.Rest)game.Tick(.05f);
            int target=game.Targets[0];Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.False);
            EnterCombat(game);Assert.That(game.Targets[0],Is.EqualTo(target));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon}),Is.True);game.Tick(.05f);
            Assert.That(Sent(game,target,0).Length,Is.EqualTo(1));
        }
        [Test]
        public void SummaryRoundTripPreservesIncomeEliminationsAndResultAndRejectsMalformedState()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());
            EnterCombat(game);game.Execute(0,new PlayerCommand{kind=CommandKind.Summon});LethalLeak(game,1,1001);game.Tick(.05f);
            var copy=JsonUtility.FromJson<MatchSummary>(JsonUtility.ToJson(game.Summary("test")));
            Assert.That(copy.IsValid(3),Is.True);Assert.That(copy.players[0].income,Is.EqualTo(11));Assert.That(copy.players[1].eliminated,Is.True);
            copy.players[0].id=2;Assert.That(copy.IsValid(3),Is.False);
            copy=game.Summary("test");copy.players[0].target=0;Assert.That(copy.IsValid(3),Is.False);
            copy=game.Summary("test");copy.finished=true;copy.winner=0;Assert.That(copy.IsValid(3),Is.False);
        }
        [TestCase("minotaur",250000,.35f,5)]
        [TestCase("skeleton_warrior",18000,.65f,2)]
        [TestCase("alien_grunt",8000,1f,1)]
        [TestCase("werewolf",60000,2.4f,1)]
        public void AssaultPurchasesUseTheirProfileWithoutIncomeOrChangingComputerWaves(string id,int hp,float speed,int leak)
        {
            var catalog=Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog").CreateRuntimeCatalog();
            catalog.TryGet(id,out var definition);var rules=Fast();rules.waves=WaveSettingsAsset.LoadSettings();var game=new MatchEngine(Board(),new[]{false,false},rules,catalog,definition.multiplayer.unlockWave);EnterCombat(game);var buyer=game.Boards[0];buyer.Gold=definition.multiplayer.price+100;
            int income=buyer.Income;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId=id}),Is.True);game.Tick(.05f);
            var attack=Sent(game,1,0).Single();Assert.That(attack.maxHp,Is.EqualTo((int)Math.Round(hp*(double)WavePlanner.ProgressionHealthScale(rules.waves,definition.multiplayer.unlockWave))));Assert.That(attack.speed,Is.EqualTo(speed*WavePlanner.ProgressionSpeedScale(rules.waves,definition.multiplayer.unlockWave)));Assert.That(attack.leakDamage,Is.EqualTo(leak));Assert.That(buyer.Income,Is.EqualTo(income));Assert.That(buyer.Gold,Is.EqualTo(100));
            var target=game.Boards[1];target.Spawn(10001,-1,1,id,1);var wave=target.Minions.Concat(target.PendingCreatures).First(m=>m.id==10001);
            Assert.That(wave.maxHp,Is.EqualTo(definition.stats.health));Assert.That(wave.speed,Is.EqualTo(definition.stats.speed));Assert.That(wave.leakDamage,Is.EqualTo(definition.stats.leakDamage));
        }
        [Test]
        public void AssaultProfileValidationRejectsInvalidStatsAndCopyKeepsProfilesIsolated()
        {
            var monster=new MonsterDefinition();monster.multiplayer.useAttackStats=true;monster.multiplayer.attackHealth=0;monster.multiplayer.attackSpeed=float.NaN;
            Assert.Throws<ArgumentException>(()=>new MonsterCatalog(new[]{monster}));
            monster.multiplayer.attackHealth=1400;monster.multiplayer.attackSpeed=.55f;var catalog=new MonsterCatalog(new[]{monster});monster.multiplayer.attackHealth=1;catalog.TryGet("orc",out var copy);Assert.That(copy.multiplayer.attackHealth,Is.EqualTo(1400));
        }
        [Test]
        public void InvalidCommandsNeverSpendGold()
        {
            var game=new MatchEngine(Board(),new[]{false,true},Fast());int gold=game.Boards[0].Gold;
            Assert.That(game.Execute(8,new PlayerCommand{kind=CommandKind.Refresh}),Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=9,x=2,y=2}),Is.False);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=-10}),Is.False);
            Assert.That(game.Boards[0].Gold,Is.EqualTo(gold));
        }
    }
}

