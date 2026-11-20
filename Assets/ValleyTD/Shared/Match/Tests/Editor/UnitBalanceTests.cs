using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ValleyTD.Monsters;

namespace ValleyTD.Match.Tests
{
    public sealed class UnitBalanceTests
    {
        private static MonsterCatalog Catalog()=>Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog").CreateRuntimeCatalog();
        private static BoardDefinition Map()
        {
            var cells=Enumerable.Range(0,8).SelectMany(x=>Enumerable.Range(0,6).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            return new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(7,5));
        }
        private static MatchRules Rules()=>new MatchRules{openingFreeRaises=0,startingGold=100000,startingLives=10000,buildSeconds=.1f,rotationSeconds=.1f,combatSeconds=25,waves=WaveSettingsAsset.LoadSettings()};
        private static void Fight(MatchEngine game){while(game.Clock.Phase!=RoundPhase.Combat)game.Tick(.05f);}
        [Test]
        public void RosterHasTwoOpeningUnitsFourPerHigherTierAndTwoBosses()
        {
            var catalog=Catalog();var units=catalog.Ids.Select(id=>{catalog.TryGet(id,out var m);return m;}).ToArray();
            Assert.That(units.Length,Is.EqualTo(16));Assert.That(units.Where(m=>m.multiplayer.tier==1).Select(m=>m.id),Is.EquivalentTo(new[]{"chicken","cat"}));
            for(int tier=2;tier<=4;tier++)Assert.That(units.Where(m=>m.multiplayer.tier==tier).Select(m=>m.multiplayer.role),Is.EquivalentTo(new[]{SummonRole.Fast,SummonRole.Money,SummonRole.Tank,SummonRole.Normal}));
            Assert.That(units.Count(m=>m.multiplayer.role==SummonRole.Boss&&m.multiplayer.price==1000&&m.multiplayer.unlockWave==10),Is.EqualTo(2));
            foreach(var role in new[]{SummonRole.Fast,SummonRole.Money,SummonRole.Tank,SummonRole.Normal})
            {
                var tiers=units.Where(m=>m.multiplayer.tier>=2&&m.multiplayer.tier<=4&&m.multiplayer.role==role).OrderBy(m=>m.multiplayer.tier).ToArray();
                for(int i=1;i<3;i++){Assert.That(tiers[i].multiplayer.price,Is.EqualTo(tiers[i-1].multiplayer.price*10));Assert.That(tiers[i].multiplayer.attackHealth,Is.EqualTo(tiers[i-1].multiplayer.attackHealth*10));}
            }
            Assert.That(units.Where(m=>m.multiplayer.role!=SummonRole.Money).Select(m=>m.multiplayer.incomeGain),Is.All.Zero);
        }
        [Test]
        public void LockedUnitsNeverSpendGoldAndUnlockAtCorrectFight()
        {
            var catalog=Catalog();var game=new MatchEngine(Map(),new[]{false,false},Rules(),catalog);Fight(game);int gold=game.Boards[0].Gold;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="orc"}),Is.False);Assert.That(game.Boards[0].Gold,Is.EqualTo(gold));
            var unlocked=new MatchEngine(Map(),new[]{false,false},Rules(),catalog,3);Fight(unlocked);
            Assert.That(unlocked.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="orc"}),Is.True);
        }
        [Test]
        public void TenSavedBossesAreAllowedAndCostTenThousandGold()
        {
            var game=new MatchEngine(Map(),new[]{false,false},Rules(),Catalog(),10);Fight(game);var buyer=game.Boards[0];buyer.Gold=10000;int income=buyer.Income;
            Assert.That(game.Execute(0,new PlayerCommand{kind=CommandKind.Summon,monsterId="minotaur",count=10}),Is.True);Assert.That(buyer.Gold,Is.Zero);Assert.That(buyer.Income,Is.EqualTo(income));
            game.Tick(.05f);Assert.That(game.Boards[1].Minions.Concat(game.Boards[1].PendingCreatures).Count(m=>m.attacker==0&&m.monsterId=="minotaur"),Is.EqualTo(10));
        }
        [Test]
        public void WavesAndPaidSendsGrowInHealthAndSpeedWithoutEndlessCrowdExplosion()
        {
            var catalog=Catalog();var rules=Rules();catalog.TryGet("cat",out var definition);
            var board=new BoardSimulation(Map(),rules,1,catalog);board.Spawn(1,0,1,"cat",10,true,true);var cat=board.Minions.Concat(board.PendingCreatures).Single();
            Assert.That(cat.maxHp,Is.EqualTo((int)Math.Round(definition.multiplayer.attackHealth*(double)WavePlanner.ProgressionHealthScale(rules.waves,10))));
            Assert.That(cat.speed,Is.EqualTo(definition.multiplayer.attackSpeed*1.045f).Within(.0001));
            Assert.That(WavePlanner.ProgressionHealthScale(rules.waves,113),Is.GreaterThan(WavePlanner.ProgressionHealthScale(rules.waves,43)*100));
            foreach(int round in new[]{1,20,43,113,1000})Assert.That(WavePlanner.Generate(catalog,rules.waves,1,round,25).spawns.Length,Is.LessThanOrEqualTo(192));
            board.Spawn(2,-1,1,"cat",113);Assert.That(board.Minions.Concat(board.PendingCreatures).Single(m=>m.id==2).maxHp,Is.GreaterThan(definition.stats.health*1000));
        }
    }
}
