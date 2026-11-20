using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ValleyTD.Match.Tests
{
    public class HexLootTests
    {
        static BoardSimulation Board(int gold=100000)
        {
            var cells=Enumerable.Range(0,14).SelectMany(x=>Enumerable.Range(0,12).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            return new BoardSimulation(new BoardDefinition(cells,Vector2Int.zero,new Vector2Int(13,11)),new MatchRules{startingGold=gold},123);
        }
        static void PlaceFirst(BoardSimulation b)
        {
            Assert.That(b.ChooseHexPiece(b.HexBoxChoices.First(b.HasHexPiecePlacement)),Is.True);
            Assert.That(b.PlaceHexPiece(Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece)),Is.True);
        }
        [Test] public void ShopContainsOnlyFinishedTowersWithoutOpeningTerrainCards()
        {
            var b=Board();Assert.That(b.OpeningRaisesRemaining,Is.Zero);
            Assert.That(b.Offers.Length,Is.EqualTo(5));Assert.That(b.Offers,Has.No.Member(OfferKind.RaiseHex));
            Assert.That(b.OfferUsable(OfferKind.RaiseHex),Is.False);
        }
        [Test] public void CompactShopKeepsAllStarterTraitsAndRotatesFinishedTowers()
        {
            var b=Board();var seen=new System.Collections.Generic.HashSet<OfferKind>();
            var starters=new[]{OfferKind.JusticarWatchtower,OfferKind.WildfangTower,OfferKind.RunekeeperTower,OfferKind.SporebornTower};
            for(int roll=0;roll<100;roll++)
            {
                Assert.That(b.Offers.Length,Is.EqualTo(5));
                foreach(var starter in starters)Assert.That(b.Offers,Has.Member(starter));
                Assert.That(b.Offers.Distinct().Count(),Is.EqualTo(5));
                foreach(var card in b.Offers)seen.Add(card);
                Assert.That(b.Refresh(),Is.True);
            }
            Assert.That(seen,Is.SupersetOf(new[]{OfferKind.SunspireBeacon,OfferKind.SanctuaryOfGrace,OfferKind.FangBallista,OfferKind.FalconRoost,OfferKind.SpiralTotem,OfferKind.SporeMortar}));
        }
        [Test] public void FirstBoxIsFreeAndFurtherBoxesDoubleFromFifty()
        {
            var b=Board();int gold=b.Gold;
            foreach(int price in new[]{0,50,100,200,400})
            {
                Assert.That(b.HexBoxPrice,Is.EqualTo(price));Assert.That(b.OpenHexBox(),Is.True);
                gold-=price;Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.HexBoxChoices.Select(v=>v/6),Is.EqualTo(new[]{0,1,2}));
                Assert.That(b.OpenHexBox(),Is.False);PlaceFirst(b);
            }
            Assert.That(b.HexBoxPrice,Is.EqualTo(800));
            Assert.That(HexPieces.Price(100),Is.EqualTo(int.MaxValue));
        }
        [Test] public void SelectionCannotBeChangedAndBlocksTowerShopUntilPlaced()
        {
            var b=Board();Assert.That(b.OpenHexBox(),Is.True);int choice=b.HexBoxChoices[0];
            Assert.That(b.PlaceHexPiece(0),Is.False);Assert.That(b.ChooseHexPiece(choice),Is.True);
            Assert.That(b.ChooseHexPiece(b.HexBoxChoices[1]),Is.False);Assert.That(b.Refresh(),Is.False);
            Assert.That(b.OfferUsable(OfferKind.JusticarWatchtower),Is.False);
            int anchor=Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece);var old=(float[])b.Heights.Clone();
            Assert.That(b.PlaceHexPiece(anchor),Is.True);Assert.That(b.Heights.Where((h,i)=>h!=old[i]).Count(),Is.EqualTo(4));
            Assert.That(b.HexBoxPending,Is.False);Assert.That(b.PendingHexPiece,Is.EqualTo(-1));Assert.That(b.OfferUsable(OfferKind.JusticarWatchtower),Is.True);
        }
        [Test] public void InvalidPlacementsDoNotPartiallyRaiseOrConsumeThePiece()
        {
            var b=Board();b.OpenHexBox();b.ChooseHexPiece(b.HexBoxChoices[2]);var old=(float[])b.Heights.Clone();int revision=b.RouteRevision;
            Assert.That(b.PlaceHexPiece(b.Definition.Spawn),Is.False);Assert.That(b.PlaceHexPiece(-1),Is.False);
            Assert.That(b.Heights,Is.EqualTo(old));Assert.That(b.RouteRevision,Is.EqualTo(revision));Assert.That(b.HexBoxPending,Is.True);
            int anchor=Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece);var cells=b.HexPieceCells(b.PendingHexPiece,anchor);
            b.Towers[cells[0]]=true;Assert.That(b.CanPlaceHexPiece(anchor),Is.False);b.Towers[cells[0]]=false;
            b.Definition.Cells[cells[0]].river=true;Assert.That(b.CanPlaceHexPiece(anchor),Is.False);b.Definition.Cells[cells[0]].river=false;
            Assert.That(b.PlaceHexPiece(anchor),Is.True);Assert.That(b.Heights.Where((h,i)=>h!=old[i]).Count(),Is.EqualTo(5));
            Assert.That(b.Distances[b.Definition.Spawn],Is.GreaterThanOrEqualTo(0));
        }
        [Test] public void WholePieceRouteValidationRejectsACompleteWall()
        {
            var cells=Enumerable.Range(0,6).SelectMany(x=>Enumerable.Range(0,4).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,y*Mathf.Sqrt(3))})).ToArray();
            var b=new BoardSimulation(new BoardDefinition(cells,new Vector2Int(0,1),new Vector2Int(5,1)),new MatchRules(),1);
            // Axial r axis is a straight column; four tiles span the entire map height.
            int variant=1,anchor=b.Definition.Index(2,0);var old=(float[])b.Heights.Clone();
            Assert.That(b.CanPlaceHexPiece(variant,anchor),Is.False);Assert.That(b.Heights,Is.EqualTo(old));
        }
        [Test] public void CannotAffordNextBoxAndCannotForgeAChoice()
        {
            var b=Board(0);Assert.That(b.OpenHexBox(),Is.True);
            int forged=Enumerable.Range(0,HexPieces.VariantCount).First(v=>!b.HexBoxChoices.Contains(v));Assert.That(b.ChooseHexPiece(forged),Is.False);
            PlaceFirst(b);Assert.That(b.OpenHexBox(),Is.False);Assert.That(b.HexBoxesOpened,Is.EqualTo(1));Assert.That(b.Gold,Is.Zero);
        }
        [Test] public void FixedFootprintsStayConnectedAcrossBothColumnParities()
        {
            var b=Board();for(int v=0;v<HexPieces.VariantCount;v++)foreach(int x in new[]{6,7})
            {
                var cells=b.HexPieceCells(v,b.Definition.Index(x,5));Assert.That(cells.Distinct().Count(),Is.EqualTo(v/6==2?5:4));
                var reached=new System.Collections.Generic.HashSet<int>{cells[0]};
                for(int i=0;i<5;i++)foreach(int c in cells)if(b.Definition.Neighbours[c].Any(reached.Contains))reached.Add(c);
                Assert.That(reached.Count,Is.EqualTo(cells.Length));
            }
        }
    }
}
