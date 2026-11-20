using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ValleyTD.Monsters;

namespace ValleyTD.Match.Tests
{
    public sealed class WaveBalanceTests
    {
        [Test]
        public void EarlyWaveArrivesAsACompactPackWithinTheSpawnWindow()
        {
            var settings=WaveSettingsAsset.LoadSettings();var wave=WavePlanner.Generate(Catalog(),settings,1347,1,25);
            Assert.That(wave.spawns.Length,Is.EqualTo(12));
            Assert.That(wave.spawns.Last().at,Is.LessThan(.6f));
            var later=WavePlanner.Generate(Catalog(),settings,1347,9,25);
            Assert.That(later.spawns.All(s=>s.at>=0&&s.at<20),Is.True);
            Assert.That(later.spawns.Select(s=>s.at),Is.Ordered);
        }
        [Test]
        public void AuthoredProgressionKeepsCountsAndSpawnsWithinTwentySeconds()
        {
            var settings=WaveSettingsAsset.LoadSettings();var catalog=Catalog();
            int[] totals={12,22,36,44,52,64,72,84,100,120,140,160,180,220,240,280,320,380,440,500};
            Assert.That(settings.useProgression,Is.True);
            for(int wave=1;wave<=20;wave++)
            {
                var a=WavePlanner.Generate(catalog,settings,1347,wave,25);
                var b=WavePlanner.Generate(catalog,settings,1348,wave,25);
                Assert.That(a.spawns.Length,Is.EqualTo(Math.Min(totals[wave-1],settings.progressionUnitCap)));
                Assert.That(a.spawns.Select(s=>s.at),Is.Ordered);
                Assert.That(a.spawns.All(s=>s.at>=0&&s.at<20),Is.True);
                Assert.That(a.spawns.Select(s=>s.monsterId).OrderBy(s=>s),Is.EqualTo(b.spawns.Select(s=>s.monsterId).OrderBy(s=>s)));
                foreach(var group in settings.progression[wave-1].groups)
                    Assert.That(a.spawns.Count(s=>s.monsterId==group.monsterId),Is.EqualTo(Math.Min(totals[wave-1],settings.progressionUnitCap)*group.count/(double)totals[wave-1]).Within(1));
            }
            Assert.That(WavePlanner.Generate(catalog,settings,1,21,25).spawns.Length,Is.EqualTo(settings.progressionUnitCap));
            var capped=WavePlanner.Generate(catalog,settings,1,1000,25);
            Assert.That(capped.spawns.Length,Is.EqualTo(settings.progressionUnitCap));Assert.That(capped.capped,Is.True);
            var shortFight=WavePlanner.Generate(catalog,settings,1,20,.23f);
            Assert.That(shortFight.spawns.All(s=>s.at<.23f),Is.True);
            var copy=settings.Copy();copy.progression[0].groups[0].count++;
            Assert.That(settings.progression[0].groups[0].count,Is.EqualTo(12));
        }

        private static WaveSettings BudgetSettings(){var s=WaveSettingsAsset.LoadSettings();s.useProgression=false;s.maxUnits=256;return s;}
        private static MonsterCatalog Catalog()=>Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog").CreateRuntimeCatalog();
        private static BalanceScenario Scenario()=>new BalanceScenario{rounds=2,rules=new MatchRules{openingFreeRaises=0,seed=1347,buildSeconds=.5f,rotationSeconds=.2f,combatSeconds=4,restSeconds=.3f,tickSeconds=.05f,startingLives=1000,waves=BudgetSettings()}};
        [Test]
        public void WavePlansAreSeededBudgetedOrderedAndVaryAcrossSeeds()
        {
            var settings=BudgetSettings();var catalog=Catalog();
            var first=WavePlanner.Generate(catalog,settings,1347,1,25);
            Assert.That(JsonUtility.ToJson(first),Is.EqualTo(JsonUtility.ToJson(WavePlanner.Generate(catalog,settings,1347,1,25))));
            Assert.That(first.spent,Is.InRange((int)(first.budget*.9f),first.budget));
            Assert.That(first.spawns.Select(s=>s.at),Is.Ordered);
            Assert.That(first.spawns.All(s=>s.at>=0&&s.at<25),Is.True);
            Assert.That(first.capped,Is.False);
            var other=WavePlanner.Generate(catalog,settings,1348,1,25);
            Assert.That(first.spawns.Select(s=>s.monsterId+"@"+s.at.ToString("R",System.Globalization.CultureInfo.InvariantCulture)),Is.Not.EqualTo(other.spawns.Select(s=>s.monsterId+"@"+s.at.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(WavePlanner.Generate(catalog,settings,1347,2,25).budget,Is.GreaterThan(first.budget));
        }
        [Test]
        public void AllBoardsShareWavePlanAndShopRollsDoNotChangeIt()
        {
            var scenario=Scenario();scenario.players=3;
            var board=scenario.CreateBoard();var a=new MatchEngine(board,new[]{false,false,false},scenario.rules,Catalog());
            var b=new MatchEngine(board,new[]{false,false,false},scenario.rules,Catalog());
            a.Execute(0,new PlayerCommand{kind=CommandKind.Refresh});
            while(a.Clock.Phase!=RoundPhase.Combat){a.Tick(.05f);b.Tick(.05f);}
            Assert.That(JsonUtility.ToJson(a.CurrentWave),Is.EqualTo(JsonUtility.ToJson(b.CurrentWave)));
            while(a.Clock.Phase==RoundPhase.Combat)a.Tick(.05f);
            Assert.That(a.Boards.Select(p=>p.Spawned),Is.All.EqualTo(a.CurrentWave.spawns.Length));
        }
        [Test]
        public void LatePlannedSpawnsAreNotLostAtFightEndAndUnitCapsAreExplicit()
        {
            var s=Scenario();s.rules.combatSeconds=.23f;s.rules.waves.baseBudget=500;s.rules.waves.spawnJitter=.4f;
            var game=new MatchEngine(s.CreateBoard(),new[]{false},s.rules,Catalog());
            while(game.Clock.Phase!=RoundPhase.Rest)game.Tick(.05f);
            Assert.That(game.TotalSpawned,Is.EqualTo(game.CurrentWave.spawns.Length));
            var settings=s.rules.waves.Copy();settings.maxUnits=1;
            Assert.That(WavePlanner.Generate(Catalog(),settings,1,1,25).capped,Is.True);
        }
        [Test]
        public void SimulationIsIdenticalAcrossBatchSizesAndLedgerReconciles()
        {
            var scenario=Scenario();scenario.actions=new[]{new BalanceAction{tick=0,kind=CommandKind.Refresh}};
            var a=new BalanceSimulation(scenario,Catalog(),"test-source");var b=new BalanceSimulation(scenario,Catalog(),"test-source");
            while(!a.Finished)a.Step(1);while(!b.Finished)b.Step(1000);
            Assert.That(JsonUtility.ToJson(a.Result),Is.EqualTo(JsonUtility.ToJson(b.Result)));
            Assert.That(a.Result.commands.Single().accepted,Is.True);
            Assert.That(a.Result.rows.Sum(r=>r.spent),Is.EqualTo(5));
            foreach(var row in a.Result.rows)
            {
                Assert.That(row.endGold,Is.EqualTo(row.startGold+row.income+row.killGold-row.spent));
                Assert.That(row.endLives,Is.EqualTo(row.startLives-row.lifeLoss));
            }
            Assert.That(a.Result.rows.Last().endGold,Is.EqualTo(a.Engine.Boards[0].Gold));
            Assert.That(a.Result.completedFightPhasesSurvived,Is.EqualTo(2));
            Assert.That(a.Result.remaining.Sum(r=>r.count),Is.EqualTo(a.Engine.Boards[0].Minions.Count));
        }
        [Test]
        public void LaterWaveStartsAsFreshScenarioWithoutBackfilledScore()
        {
            var scenario=Scenario();scenario.startWave=4;scenario.rounds=1;
            var simulation=new BalanceSimulation(scenario,Catalog());var report=simulation.Run();
            Assert.That(report.plans.Single().round,Is.EqualTo(4));
            Assert.That(report.events.Where(e=>e.kind=="spawn").All(e=>e.spawnRound==4),Is.True);
            Assert.That(report.completedFightPhasesSurvived,Is.EqualTo(1));
            scenario.rules.startingGold++;var changed=new BalanceSimulation(scenario,Catalog());
            Assert.That(changed.Result.configHash,Is.Not.EqualTo(report.configHash));
        }
        [Test]
        public void ProvenanceAndActualLifeLossSurviveRoundOverlap()
        {
            var s=Scenario();s.towers=Array.Empty<BalanceTower>();var board=new BoardSimulation(s.CreateBoard(),s.rules,1,Catalog());
            SimulationEvent leak=null;board.Observed+=e=>{if(e.kind=="leak")leak=e;};
            board.CurrentRound=3;board.Lives=1;board.Spawn(1,2,1,"orc",1);
            var monster=board.Minions[0];monster.cell=board.Definition.Goal;monster.position=board.Definition.Ground(monster.cell);monster.leakDamage=5;
            board.Tick(.1f);
            Assert.That(leak.round,Is.EqualTo(3));Assert.That(leak.spawnRound,Is.EqualTo(1));Assert.That(leak.attacker,Is.EqualTo(2));
            Assert.That(leak.source,Is.EqualTo("player"));Assert.That(leak.lifeLoss,Is.EqualTo(1));
        }
        [Test]
        public void InvalidScenarioAndUnaffordableWaveAreRejected()
        {
            var scenario=Scenario();scenario.startWave=0;Assert.Throws<ArgumentException>(()=>new BalanceSimulation(scenario,Catalog()));
            var settings=BudgetSettings();settings.baseBudget=1;
            Assert.Throws<ArgumentException>(()=>WavePlanner.Generate(Catalog(),settings,1,1,25));
            settings.spawnJitter=float.NaN;Assert.Throws<ArgumentException>(()=>settings.Validate());
        }
        [Test]
        public void SingleEligibleTypeAndUnlocksRemainUsable()
        {
            var orc=new MonsterDefinition();var skeleton=new MonsterDefinition{id="skeleton"};skeleton.wave.unlockWave=2;
            var catalog=new MonsterCatalog(new[]{orc,skeleton});var settings=BudgetSettings();
            var first=WavePlanner.Generate(catalog,settings,1347,1,25);
            Assert.That(first.spawns.All(s=>s.monsterId=="orc"),Is.True);
            Assert.That(first.spent,Is.EqualTo(first.budget));
            Assert.That(WavePlanner.Generate(catalog,settings,1347,2,25).spawns.Any(s=>s.monsterId=="skeleton"),Is.True);
        }
    }
}
