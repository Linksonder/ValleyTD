using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ValleyTD.Towers;
namespace ValleyTD.Match.Tests
{
    public sealed class TowerProgressionTests
    {
        private static BoardSimulation Board(TowerKind? placed=null)
        {
            var cells=Enumerable.Range(0,8).SelectMany(x=>Enumerable.Range(0,6).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            if(placed.HasValue){cells[6].height=2;cells[6].tower=true;cells[6].towerKind=placed.Value;}
            return new BoardSimulation(new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(7,5)),new MatchRules{openingFreeRaises=0,startingGold=100000},1);
        }
        private static bool Buy(BoardSimulation b,OfferKind card,int cell){b.Offers[0]=card;b.Sold[0]=false;return b.Buy(0,cell);}
        private static int Raise(BoardSimulation b)
        {
            int available=Enumerable.Range(0,b.Heights.Length).Where(b.CanBuild).DefaultIfEmpty(-1).First();
            if(available>=0)return available;
            b.ClaimGift();Assert.That(b.OpenHexBox(),Is.True);
            Assert.That(b.ChooseHexPiece(b.HexBoxChoices.First(b.HasHexPiecePlacement)),Is.True);
            Assert.That(b.PlaceHexPiece(Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece)),Is.True);
            return Enumerable.Range(0,b.Heights.Length).First(b.CanBuild);
        }
        private static int Build(BoardSimulation b,OfferKind card){int cell=Raise(b);Assert.That(Buy(b,card,cell),Is.True);return cell;}
        [Test]
        public void ShardsAreTraitBoundAndUpgradeCostsKeepRising()
        {
            var b=Board();int cell=Build(b,OfferKind.WildfangTower);
            b.TraitShards[0]=1000;
            Assert.That(b.Upgrade(cell),Is.False);
            b.TraitShards[1]=1000;int spent=0;
            for(int cost=1;cost<=20;cost++)
            {
                Assert.That(b.UpgradePrice(cell),Is.EqualTo(cost));
                Assert.That(b.Upgrade(cell),Is.True);spent+=cost;
            }
            Assert.That(b.TraitShards[0],Is.EqualTo(1000));
            Assert.That(b.TraitShards[1],Is.EqualTo(1000-spent));
            Assert.That(b.TowerDamageBonus[cell],Is.EqualTo(2).Within(.0001));
            Assert.That(b.TowerSpeedBonus[cell],Is.EqualTo(2).Within(.0001));
            Assert.That(b.Upgrade(cell,-1),Is.False);
        }
        [Test]
        public void ShardPurchasesRequireMatchingDevotionAndDoNotBuildTowers()
        {
            var b=Board();b.Offers[0]=OfferKind.JusticarShard;
            Assert.That(b.Buy(0,-1),Is.False);
            b.UnlockedAffinities[0]=10;int gold=b.Gold;
            Assert.That(b.Buy(0,-1),Is.True);
            Assert.That(b.Gold,Is.EqualTo(gold-10));
            Assert.That(b.TraitShards,Is.EqualTo(new[]{1,0,0,0}));
            Assert.That(b.Buy(0,-1),Is.False);
        }
        [Test]
        public void TowerUpgradeChoicesAreConfiguredPerForm()
        {
            var b=Board();int cell=Build(b,OfferKind.WildfangTower);
            b.Progression.Find(TowerKind.Wildfang).upgrades=new[]{new TowerUpgradeDefinition{name="Rapid",damageBonus=0,attackSpeedBonus=.25f}};
            b.TraitShards[1]=1;Assert.That(b.Upgrade(cell),Is.True);
            Assert.That(b.TowerDamageBonus[cell],Is.Zero);
            Assert.That(b.TowerSpeedBonus[cell],Is.EqualTo(.25f));
        }
        [Test]
        public void RosterContainsTheTwoAdditionalJusticarForms()
        {
            var settings=TowerProgressionAsset.Load().CreateSettings();settings.Validate();Assert.That(settings.forms.Length,Is.EqualTo(31));
            for(int trait=0;trait<TowerStats.TraitCount;trait++)
            {
                var forms=settings.forms.Where(f=>f.trait==trait&&TowerProgressionSettings.IsPlayableCard(f.card)).OrderBy(f=>f.affinityRequired).ToArray();
                Assert.That(forms.Select(f=>f.affinityRequired),Is.EqualTo(trait==2?new[]{0}:new[]{0,10,20}));
                Assert.That(forms.All(f=>!f.evolution),Is.True);
            }
            foreach(var f in TowerProgressionAsset.Load().Forms){Assert.That(f.Prefab,Is.Not.Null);Assert.That(f.Prefab.GetComponentsInChildren<Renderer>(),Is.Not.Empty);}
            var copy=settings.Copy();copy.forms[0].damage=999;Assert.That(settings.forms[0].damage,Is.Not.EqualTo(999));
        }
        [Test]
        public void ScraplingsUsesItsOwnAffinityAndShards()
        {
            var b=Board();int cell=Build(b,OfferKind.ScraplingBoltwatch);
            Assert.That(b.TowerKinds[cell],Is.EqualTo(TowerKind.ScraplingBoltwatch));
            Assert.That(b.TraitAffinities[4],Is.EqualTo(1));
            Assert.That(b.OfferUsable(OfferKind.ScraplingsShard),Is.False);
            Assert.That(BoardSimulation.IsShard(OfferKind.HexBox),Is.False);
            Assert.That(BoardSimulation.ShardCard(4),Is.EqualTo(OfferKind.ScraplingsShard));
            b.TraitShards[3]=100;Assert.That(b.Upgrade(cell),Is.False);
            b.TraitShards[4]=1;Assert.That(b.Upgrade(cell),Is.True);
            Assert.That(b.TraitShards[3],Is.EqualTo(100));
            Assert.That(b.TraitShards[4],Is.Zero);
        }
        [Test]
        public void SporebornIsAStarterWithoutUpgrades()
        {
            var b=Board();int cell=Build(b,OfferKind.SporebornTower);int gold=b.Gold;
            Assert.That(b.TowerKinds[cell],Is.EqualTo(TowerKind.Sporeborn));
            Assert.That(b.UpgradePrice(cell),Is.EqualTo(1));Assert.That(b.Upgrade(cell),Is.False);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.TowerLevels[cell],Is.EqualTo(1));
            Assert.That(ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/SporebornTower"),Is.Not.Null);
        }
        [TestCase(0)][TestCase(1)][TestCase(2)]
        public void AffinityNeverUnlocksRemovedForms(int trait)
        {
            var b=Board();var starter=b.Progression.forms.First(f=>f.trait==trait&&TowerProgressionSettings.IsBaseCard(f.card));
            for(int i=0;i<10;i++)Build(b,starter.card);
            b.UnlockedAffinities[trait]=100;int cell=Raise(b);
            foreach(var f in b.Progression.forms.Where(f=>!TowerProgressionSettings.IsPlayableCard(f.card)))
            {
                Assert.That(b.OfferUsable(f.card),Is.False);
                int gold=b.Gold;Assert.That(Buy(b,f.card,cell),Is.False);Assert.That(b.Gold,Is.EqualTo(gold));
            }
            b.Refresh();Assert.That(b.Offers.All(TowerProgressionSettings.IsPlayableCard),Is.True);
        }
        [Test]
        public void OccupiedTowersRejectAllCardsWithoutSpendingOrUpgrading()
        {
            var b=Board();int cell=Build(b,OfferKind.WildfangTower),gold=b.Gold;
            foreach(var f in b.Progression.forms)
                Assert.That(Buy(b,f.card,cell),Is.False,f.id);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.TowerLevels[cell],Is.EqualTo(1));Assert.That(b.TowerShards[cell],Is.Zero);
            Assert.That(b.TowerKinds[cell],Is.EqualTo(TowerKind.Wildfang));
        }
        [Test]
        public void EveryRefreshContainsSharedBaseTowersAndJusticarDesigns()
        {
            var b=Board();for(int i=0;i<20;i++)
            {
                foreach(var f in b.Progression.forms.Where(f=>TowerProgressionSettings.IsBaseCard(f.card)))Assert.That(b.Offers,Does.Contain(f.card));
                Assert.That(b.Offers,Has.No.Member(OfferKind.RaiseHex));
                Assert.That(b.Offers,Does.Contain(OfferKind.SunspireBeacon));
                Assert.That(b.Offers,Does.Contain(OfferKind.SanctuaryOfGrace));
                Assert.That(b.Offers.All(TowerProgressionSettings.IsPlayableCard),Is.True);b.Refresh();
            }
        }
        [TestCase(OfferKind.SunspireBeacon,TowerKind.SunspireBeacon)]
        [TestCase(OfferKind.SanctuaryOfGrace,TowerKind.SanctuaryOfGrace)]
        public void NewJusticarCardsBuildTheirOwnTowerKind(OfferKind card,TowerKind kind)
        {
            var board=Board();board.UnlockedAffinities[0]=20;int cell=Build(board,card);
            Assert.That(board.TowerKinds[cell],Is.EqualTo(kind));
            Assert.That(TowerProgressionAsset.LoadPrefab(board.Progression.Find(kind).prefabResource),Is.Not.Null);
        }
        [TestCase(OfferKind.SunspireBeacon,0,10)]
        [TestCase(OfferKind.SanctuaryOfGrace,0,20)]
        [TestCase(OfferKind.FangBallista,1,10)]
        [TestCase(OfferKind.FalconRoost,1,20)]
        [TestCase(OfferKind.SpiralTotem,3,10)]
        [TestCase(OfferKind.SporeMortar,3,20)]
        public void FinishedTowersUnlockAtExactTraitThreshold(OfferKind card,int trait,int threshold)
        {
            var board=Board();int cell=Raise(board);int gold=board.Gold;
            board.UnlockedAffinities[(trait+1)%4]=100;
            board.UnlockedAffinities[trait]=threshold-1;
            Assert.That(board.OfferUsable(card),Is.False);
            Assert.That(Buy(board,card,cell),Is.False);Assert.That(board.Gold,Is.EqualTo(gold));
            board.UnlockedAffinities[trait]=threshold;
            Assert.That(board.OfferUsable(card),Is.True);
            Assert.That(Buy(board,card,cell),Is.True);
            Assert.That(board.TowerKinds[cell],Is.EqualTo(board.Progression.Card(card).kind));
            Assert.That(board.TowerLevels[cell],Is.EqualTo(1));Assert.That(board.Upgrade(cell),Is.False);
            Assert.That(board.Gold,Is.EqualTo(gold-board.OfferPrice(card)));
        }
        [Test]
        public void OnlyBasicTowersAreUsableAtStartAndBuildsEarnAffinity()
        {
            var board=Board();
            foreach(var f in board.Progression.forms)
                Assert.That(board.OfferUsable(f.card),Is.EqualTo(TowerProgressionSettings.IsBaseCard(f.card)),f.id);
            for(int i=0;i<10;i++)Build(board,OfferKind.SporebornTower);
            Assert.That(board.UnlockedAffinities[3],Is.EqualTo(10));
            Assert.That(board.OfferUsable(OfferKind.SpiralTotem),Is.True);
            Assert.That(board.OfferUsable(OfferKind.SporeMortar),Is.False);
        }
        [TestCase(TowerKind.Sporeborn,10)][TestCase(TowerKind.DawnMortar,8)][TestCase(TowerKind.ArcaneBurst,6)]
        public void StarterAreaTowersDealLowDamageToSeveralCreatures(TowerKind kind,int damage)
        {
            var b=Board(kind);for(int i=1;i<=3;i++){b.Spawn(i,-1);var m=b.Minions.Last();m.speed=.00001f;m.hp=m.maxHp=1000;}
            b.Tick(.01f);
            var shot=b.Shots.Single();Assert.That(shot.kind,Is.EqualTo(kind));
            b.Tick(shot.duration+.01f);
            Assert.That(b.Minions.Select(m=>m.hp),Is.All.EqualTo(1000-damage));
        }
        [Test]
        public void FrostBeamSlowsMovementWithoutChangingBaseSpeedAndResetsWhenRecycled()
        {
            var b=Board(TowerKind.FrostRune);b.Spawn(1,-1);var m=b.Minions[0];b.Tick(.05f);
            Assert.That(m.slowRemaining,Is.GreaterThan(0));Assert.That(m.MovementSpeed,Is.EqualTo(m.speed*.6f).Within(.0001f));
            m.hp=0;b.Tick(.01f);b.Spawn(2,-1);Assert.That(b.Minions[0].slowRemaining,Is.Zero);Assert.That(b.Minions[0].MovementSpeed,Is.EqualTo(b.Minions[0].speed));
        }
        [TestCase(TowerKind.HighJusticar,TowerKind.JusticarWatchtower)]
        [TestCase(TowerKind.Elderfang,TowerKind.Wildfang)]
        [TestCase(TowerKind.PrismBeam,TowerKind.Runekeeper)]
        public void TopSingleTargetUnlocksHaveAtLeastTwiceTheStarterDpsPerGold(TowerKind high,TowerKind starter)
        {
            var settings=TowerProgressionAsset.Load().CreateSettings();var h=settings.Find(high);var b=settings.Find(starter);
            Assert.That(h.damage/h.interval/h.price,Is.GreaterThanOrEqualTo(2*b.damage/b.interval/b.price));
        }
        [TestCase(TowerKind.SolarBastion,TowerKind.Judgment)]
        [TestCase(TowerKind.Cataclysm,TowerKind.StormGlyph)]
        [TestCase(TowerKind.Worldthorn,TowerKind.Huntmaster)]
        public void TopCrowdUnlocksImproveValueEvenWhenOnlyFiveUnitsAreHit(TowerKind high,TowerKind middle)
        {
            var settings=TowerProgressionAsset.Load().CreateSettings();var h=settings.Find(high);var b=settings.Find(middle);
            Assert.That(h.damage/h.interval/h.price,Is.GreaterThanOrEqualTo(1.49f*b.damage/b.interval/b.price));
        }
        [Test]
        public void ChapelSupportsOtherTraitsWithoutAttackingOrStacking()
        {
            var b=Board(TowerKind.VotiveChapel);int cell=b.Definition.Index(1,1);b.Heights[cell]=2;b.Towers[cell]=true;b.TowerKinds[cell]=TowerKind.Wildfang;
            b.Tick(.1f);Assert.That(b.Blessings[cell],Is.EqualTo(48));b.Tick(3);Assert.That(b.Blessings[cell],Is.EqualTo(48));Assert.That(b.Shots,Is.Empty);
        }
    }
}
