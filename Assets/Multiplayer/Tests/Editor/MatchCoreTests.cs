using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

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
        private static MatchRules Fast()=>new MatchRules{seed=91,buildSeconds=1,rotationSeconds=.2f,combatSeconds=2,restSeconds=.6f,tickSeconds=.05f,waveInterval=.4f,botThinkSeconds=.2f,roundIncome=10};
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
        public void GapStopsSpawnsButNotMovementAndZeroLivesDoesNotEndSimulation()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());
            while(game.Clock.Phase!=RoundPhase.Rest)game.Tick(.05f);
            int count=game.TotalSpawned;var positions=game.Boards.SelectMany(b=>b.Minions).ToDictionary(m=>m.id,m=>m.position);
            game.Tick(.05f);Assert.That(game.TotalSpawned,Is.EqualTo(count));
            Assert.That(game.Boards.SelectMany(b=>b.Minions).Any(m=>positions.TryGetValue(m.id,out var p)&&(m.position-p).sqrMagnitude>0),Is.True);
            game.Boards[0].Lives=0;for(int i=0;i<120;i++)game.Tick(.05f);
            Assert.That(game.Boards[0].Lives,Is.Zero);Assert.That(game.TotalSpawned,Is.GreaterThan(count));
        }
        [Test]
        public void TerrainEditsProtectEndpointsAndOccupiedCellsAndRebuildSharedRoutes()
        {
            var game=new MatchEngine(Board(),new[]{false,false},Fast());var board=game.Boards[0];board.Spawn(1,1);board.Tick(.05f);
            Assert.That(board.CanRaise(board.Definition.Spawn),Is.False);Assert.That(board.CanRaise(board.Definition.Goal),Is.False);Assert.That(board.CanRaise(board.Minions[0].next),Is.False);
            int cell=Enumerable.Range(0,board.Heights.Length).First(board.CanRaise),offer=Array.FindIndex(board.Offers,o=>o==OfferKind.RaiseHex);var target=board.Definition.Cells[cell];
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=target.x,y=target.y}),Is.True);
            Assert.That(board.RouteRevision,Is.EqualTo(1));Assert.That(board.Distances[board.Definition.Spawn],Is.GreaterThanOrEqualTo(0));Assert.That(board.Gold,Is.EqualTo(25));
        }
        [Test]
        public void SummonsUseCurrentPortalAndAlreadySpawnedMinionsStayOnTheirBoard()
        {
            var game=new MatchEngine(Board(),new[]{false,false,false},Fast());int defender=game.Targets[0];
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,count=1}),Is.True);
            while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);
            var minion=game.Boards[defender].Minions.First(m=>m.attacker==0);var owner=minion.attacker;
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
            int cell=Enumerable.Range(0,board.Heights.Length).First(board.CanRaise);var target=board.Definition.Cells[cell];
            int raise=Array.FindIndex(board.Offers,o=>o==OfferKind.RaiseHex),tower=Array.FindIndex(board.Offers,o=>o==OfferKind.ArrowTower);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=raise,x=target.x,y=target.y}),Is.True);
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=tower,x=target.x,y=target.y}),Is.True);
            Assert.That(board.Towers[cell],Is.True);Assert.That(board.Distances[board.Definition.Spawn],Is.GreaterThanOrEqualTo(0));
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),Is.True);
            Assert.That(board.Gold,Is.EqualTo(gold-game.Rules.raisePrice-game.Rules.towerPrice-game.Rules.refreshPrice));
            while(game.Clock.Phase!=RoundPhase.PortalRotation)game.Tick(.05f);
            Assert.That(game.CanBuild||game.Summary("test").CanBuild,Is.False);
        }
        [Test]
        public void WildfangOfferPurchasesItsOwnTowerKindForTowerPrice()
        {
            var definition=Board();definition.Cells[definition.Index(1,1)].height=2;
            var game=new MatchEngine(definition,new[]{false,false},Fast());var board=game.Boards[0];
            Assert.That(board.Offers,Does.Contain(OfferKind.ArrowTower));Assert.That(board.Offers,Does.Contain(OfferKind.RaiseHex));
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
            board.Spawn(1,1);board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(48));Assert.That(board.BeamTargets[cell],Is.EqualTo(1));Assert.That(board.Shots,Is.Empty);
            Assert.That(board.BeamEnds[cell].y,Is.EqualTo(board.Minions[0].position.y+.3f).Within(.001f));
            for(int i=0;i<9;i++)board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(42));
            board.Tick(.1f);Assert.That(board.Minions[0].hp,Is.EqualTo(40));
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
            Assert.That(target.hp,Is.EqualTo(48));Assert.That(board.BeamTargets[cell],Is.EqualTo(1));
            board.Spawn(2,0);var other=board.Minions[1];other.speed=0;other.position=definition.Cells[cell].position+Vector3.up;
            board.Tick(.1f);Assert.That(board.BeamTargets[cell],Is.EqualTo(1));Assert.That(target.hp,Is.EqualTo(48));Assert.That(other.hp,Is.EqualTo(50));
            target.position=new Vector3(100,1,100);other.position=new Vector3(100,1,100);board.Tick(.1f);
            Assert.That(board.BeamTargets[cell],Is.Zero);Assert.That(target.hp,Is.EqualTo(48));
            target.position=definition.Ground(definition.Spawn);target.hp=2;int gold=board.Gold;board.Tick(.1f);
            Assert.That(board.Gold,Is.EqualTo(gold+1));Assert.That(board.BeamTargets[cell],Is.Zero);Assert.That(board.Shots,Is.Empty);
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

