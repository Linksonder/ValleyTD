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
            var board=new BoardSimulation(new BoardDefinition(cells,Vector2Int.zero,new Vector2Int(13,11)),new MatchRules{startingGold=gold},123);board.ClaimGift();return board;
        }
        static void PlaceFirst(BoardSimulation b)
        {
            Assert.That(b.ChooseHexPiece(b.HexBoxChoices.First(b.HasHexPiecePlacement)),Is.True);
            Assert.That(b.PlaceHexPiece(Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece)),Is.True);
        }
        static BoardSimulation MazeBoard(int capacity=9,int limit=20)
        {
            var board=new BoardSimulation(Board().Definition,new MatchRules{startingGold=1000,maze=new MazeSettings{enabled=true,capacity=capacity,stackLimit=limit}},71);
            Assert.That(board.OpenGift(),Is.True);Assert.That(board.ChooseGiftPiece(0),Is.True);
            Assert.That(board.PlaceHexPiece(Enumerable.Range(0,board.Heights.Length).First(board.CanPlaceHexPiece)),Is.True);return board;
        }
        [Test] public void DirectNormalHexPurchasePlacesImmediatelyWithoutUsingInventory()
        {
            var b=MazeBoard();int gold=b.Gold;
            Assert.That(b.BuyPlaceNormalHex(b.Definition.Spawn),Is.False);Assert.That(b.Gold,Is.EqualTo(gold));
            int cell=Enumerable.Range(0,b.Heights.Length).First(b.CanBuyPlaceNormalHex);
            Assert.That(b.BuyPlaceNormalHex(cell),Is.True);Assert.That(b.Heights[cell],Is.EqualTo(1+BoardSimulation.RaiseHeightIncrement));
            Assert.That(b.Gold,Is.EqualTo(gold-b.MazeRules.normalHexPrice));Assert.That(b.InventoryUsed,Is.Zero);
            gold=b.Gold;Assert.That(b.BuyPlaceNormalHex(cell),Is.False);Assert.That(b.Gold,Is.EqualTo(gold));
        }
        [Test] public void NormalHexStacksRemainLimitedAndTowersUseDirectPlacement()
        {
            var b=MazeBoard(1,3);for(int i=0;i<3;i++)Assert.That(b.BuyNormalHex(),Is.True);
            int gold=b.Gold;Assert.That(b.BuyNormalHex(),Is.False);Assert.That(b.Gold,Is.EqualTo(gold));
            b.Offers[0]=OfferKind.JusticarWatchtower;Assert.That(b.OfferUsable(OfferKind.JusticarWatchtower),Is.True);
            Assert.That(b.Buy(0,-1),Is.False);Assert.That(b.Buy(0,b.Definition.Spawn),Is.False);
            Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.Sold[0],Is.False);
            int target=Enumerable.Range(0,b.Heights.Length).First(b.CanBuild);
            Assert.That(b.Buy(0,target),Is.True);Assert.That(b.Towers[target],Is.True);Assert.That(b.Sold[0],Is.True);
            Assert.That(b.Gold,Is.EqualTo(gold-b.OfferPrice(OfferKind.JusticarWatchtower)));
            Assert.That(b.InventoryUsed,Is.EqualTo(1));Assert.That(b.Inventory[0].item,Is.EqualTo(OfferKind.RaiseHex));Assert.That(b.Inventory[0].count,Is.EqualTo(3));
        }
        [Test] public void MazeInventoryPlacementConsumesOnlyValidClicksAndDoesNotChargeAgain()
        {
            var b=MazeBoard();b.BuyNormalHex();b.BuyNormalHex();int slot=Array.FindIndex(b.Inventory,s=>s?.item==OfferKind.RaiseHex),gold=b.Gold;
            Assert.That(b.PlaceInventory(slot,b.Definition.Spawn),Is.False);Assert.That(b.Inventory[slot].count,Is.EqualTo(2));
            int cell=Enumerable.Range(0,b.Heights.Length).First(c=>b.CanPlaceInventory(slot,c));
            Assert.That(b.PlaceInventory(slot,cell),Is.True);Assert.That(b.CanPlaceInventory(slot,cell),Is.False);Assert.That(b.Inventory[slot].count,Is.EqualTo(1));Assert.That(b.Gold,Is.EqualTo(gold));
            cell=Enumerable.Range(0,b.Heights.Length).First(c=>b.CanPlaceInventory(slot,c));Assert.That(b.PlaceInventory(slot,cell),Is.True);Assert.That(b.Inventory[slot],Is.Null);
        }
        [Test] public void GiftAlwaysOffersAllBonusesAndRequiresImmediatePermanentPlacement()
        {
            var b=MazeBoard();b.GrantGift();Assert.That(b.BuyNormalHex(),Is.False);Assert.That(b.OpenGift(),Is.True);
            Assert.That(b.HexBoxChoices.Length,Is.EqualTo(3));foreach(int shape in b.HexBoxChoices)Assert.That(b.HasHexPiecePlacement(shape),Is.True);
            Assert.That(b.StoreHexPiece(b.HexBoxChoices[0]),Is.False);Assert.That(b.Refresh(),Is.False);
            Assert.That(b.ChooseGiftPiece(1),Is.True);Assert.That(b.ReturnHexPiece(),Is.False);
            int anchor=Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece);int empowered=b.HexPieceCells(b.PendingHexPiece,anchor)[b.GiftEmpoweredCells[1]];
            Assert.That(b.PlaceHexPiece(anchor),Is.True);Assert.That(b.EmpoweredHexes[empowered],Is.EqualTo(HexEmpowerment.Reach));Assert.That(b.InventoryUsed,Is.Zero);
            Assert.That(b.EmpowerRange(empowered),Is.EqualTo(.2f));Assert.That(b.CanPlaceHexPiece(b.HexBoxChoices.FirstOrDefault(),anchor),Is.False);
        }
        [Test] public void EmpowermentChangesOnlyTheTowerOnItsHex()
        {
            var b=MazeBoard();int powered=Array.FindIndex(b.EmpoweredHexes,e=>e==HexEmpowerment.Power);
            b.Offers[0]=OfferKind.JusticarWatchtower;Assert.That(b.Buy(0,powered),Is.True);b.Sold[0]=false;
            int ordinary=Enumerable.Range(0,b.Heights.Length).First(c=>b.EmpoweredHexes[c]==HexEmpowerment.None&&b.CanBuild(c));Assert.That(b.Buy(0,ordinary),Is.True);
            var damage=typeof(BoardSimulation).GetMethod("AttackDamage",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            Assert.That(damage.Invoke(b,new object[]{powered}),Is.EqualTo(25));Assert.That(damage.Invoke(b,new object[]{ordinary}),Is.EqualTo(20));
            b.EmpoweredHexes[powered]=HexEmpowerment.Reach;Assert.That(b.AttackRange(powered),Is.EqualTo(5));Assert.That(b.AttackRange(ordinary),Is.EqualTo(4));
            b.EmpoweredHexes[powered]=HexEmpowerment.Haste;Assert.That(b.AttackInterval(powered),Is.EqualTo(1f/1.2f).Within(.001f));Assert.That(b.AttackInterval(ordinary),Is.EqualTo(1));
        }
        [Test] public void GiftFallbackNeverBlocksAndPreviewDoesNotMutateTerrain()
        {
            var b=MazeBoard();var before=(float[])b.Heights.Clone();b.PreviewRouteAfter(new[]{b.Definition.Spawn});Assert.That(b.Heights,Is.EqualTo(before));
            var path=b.PreferredHordePath.ToArray();for(int c=0;c<b.Heights.Length;c++)if(!path.Contains(c))b.Heights[c]=2;
            b.GrantGift();int gold=b.Gold;Assert.That(b.OpenGift(),Is.True);Assert.That(b.HexBoxPending,Is.False);Assert.That(b.GiftBlocking,Is.False);Assert.That(b.Gold,Is.EqualTo(gold+b.MazeRules.noFitGold));
        }
        [Test] public void ShopOffersSingleHexesWithoutFreeOpeningTerrainCards()
        {
            var b=Board();Assert.That(b.OpeningRaisesRemaining,Is.Zero);
            Assert.That(b.Offers.Length,Is.EqualTo(5));
            Assert.That(b.OfferUsable(OfferKind.RaiseHex),Is.True);
        }
        [Test] public void CompactShopRotatesFiveStarterTraitsAndFinishedTowers()
        {
            var b=Board();var seen=new System.Collections.Generic.HashSet<OfferKind>();
            var starters=new[]{OfferKind.JusticarWatchtower,OfferKind.WildfangTower,OfferKind.RunekeeperTower,OfferKind.SporebornTower,OfferKind.ScraplingBoltwatch};
            for(int roll=0;roll<100;roll++)
            {
                Assert.That(b.Offers.Length,Is.EqualTo(5));
                Assert.That(b.Offers.Count(o=>starters.Contains(o)),Is.EqualTo(4));
                Assert.That(b.Offers.Distinct().Count(),Is.EqualTo(5));
                foreach(var card in b.Offers)seen.Add(card);
                Assert.That(b.Refresh(),Is.True);
            }
            Assert.That(seen,Is.SupersetOf(starters));
            Assert.That(seen,Is.SupersetOf(new[]{OfferKind.SunspireBeacon,OfferKind.SanctuaryOfGrace,OfferKind.FangBallista,OfferKind.FalconRoost,OfferKind.SpiralTotem,OfferKind.SporeMortar}));
        }
        [Test] public void SingleHexOfferOccursInAboutAQuarterOfShops()
        {
            var b=Board();int seen=0;
            for(int i=0;i<1000;i++){seen+=b.Offers.Count(o=>o==OfferKind.RaiseHex);Assert.That(b.Refresh(),Is.True);}
            Assert.That(seen,Is.InRange(200,300));
        }
        [Test] public void SingleHexIsPaidAndPlacedTogetherWithoutEnteringInventory()
        {
            var b=Board();b.Offers[0]=OfferKind.RaiseHex;int gold=b.Gold,boxes=b.HexBoxes;
            Assert.That(b.Buy(0,b.Definition.Spawn),Is.False);Assert.That(b.Gold,Is.EqualTo(gold));Assert.That(b.Sold[0],Is.False);
            int cell=Enumerable.Range(0,b.Heights.Length).First(c=>b.CanApplyOffer(0,c));var old=(float[])b.Heights.Clone();
            Assert.That(b.Buy(0,cell),Is.True);Assert.That(b.Heights[cell],Is.EqualTo(old[cell]+BoardSimulation.RaiseHeightIncrement));Assert.That(b.Gold,Is.EqualTo(gold-b.OfferPrice(OfferKind.RaiseHex)));
            Assert.That(b.Heights.Where((h,i)=>h!=old[i]).Count(),Is.EqualTo(1));Assert.That(b.Sold[0],Is.True);
            Assert.That(b.StoredHexPieces,Is.Empty);Assert.That(b.HexBoxes,Is.EqualTo(boxes));
            b.Sold[0]=false;Assert.That(b.CanApplyOffer(0,cell),Is.False); // Cannot stack it on existing raised terrain.
        }
        [Test] public void StoredPiecesCanBeEquippedReturnedAndPlacedWithoutDuplication()
        {
            var b=Board();Assert.That(b.OpenHexBox(),Is.True);int variant=b.HexBoxChoices[0];
            Assert.That(b.StoreHexPiece(variant),Is.True);Assert.That(b.HexBoxPending,Is.False);
            Assert.That(b.PendingHexPiece,Is.EqualTo(-1));Assert.That(b.StoredHexPieces,Is.EqualTo(new[]{variant}));
            Assert.That(b.StoreHexPiece(variant),Is.False);Assert.That(b.EquipHexPiece(-1),Is.False);Assert.That(b.EquipHexPiece(1),Is.False);
            Assert.That(b.EquipHexPiece(0),Is.True);Assert.That(b.ReturnHexPiece(),Is.True);Assert.That(b.StoredHexPieces.Count,Is.EqualTo(1));
            Assert.That(b.EquipHexPiece(0),Is.True);Assert.That(b.PlaceHexPiece(-1),Is.False);Assert.That(b.StoredHexPieces.Count,Is.EqualTo(1));
            Assert.That(b.PlaceHexPiece(Enumerable.Range(0,b.Heights.Length).First(b.CanPlaceHexPiece)),Is.True);
            Assert.That(b.StoredHexPieces,Is.Empty);Assert.That(b.EquippedHexIndex,Is.EqualTo(-1));
        }
        [Test] public void FullInventoryDoesNotConsumeBoxes()
        {
            var b=Board();for(int i=0;i<BoardSimulation.InventoryPieceCapacity;i++)b.StoredHexPieces.Add(0);
            Assert.That(b.OpenHexBox(),Is.False);Assert.That(b.HexBoxes,Is.EqualTo(1));
        }
        [Test] public void GiftsMustBeCollectedAndOpeningDoesNotSpendGold()
        {
            var b=Board(0);Assert.That(b.HexBoxes,Is.EqualTo(1));
            b.GrantGift();Assert.That(b.HexBoxes,Is.EqualTo(1));Assert.That(b.ClaimGift(),Is.True);
            Assert.That(b.ClaimGift(),Is.False);Assert.That(b.HexBoxes,Is.EqualTo(2));
            Assert.That(b.OpenHexBox(),Is.True);Assert.That(b.Gold,Is.Zero);Assert.That(b.HexBoxes,Is.EqualTo(1));
        }
        [Test] public void GiftOpensDirectlyAndOnlyChosenHexEntersInventory()
        {
            var b=Board(0);b.OpenHexBox();b.StoreHexPiece(b.HexBoxChoices[0]);
            int stored=b.StoredHexPieces.Count;b.GrantGift();
            Assert.That(b.HexBoxes,Is.Zero);Assert.That(b.OpenGift(),Is.True);Assert.That(b.HexBoxes,Is.Zero);
            Assert.That(b.HexBoxPending,Is.True);Assert.That(b.OpenGift(),Is.False);
            Assert.That(b.StoreHexPiece(b.HexBoxChoices[0]),Is.True);Assert.That(b.StoredHexPieces.Count,Is.EqualTo(stored+1));
            Assert.That(b.HexBoxes,Is.Zero);Assert.That(b.Gold,Is.Zero);
        }
        [Test] public void FirstBoxIsFreeAndFurtherBoxesDoubleFromFifty()
        {
            var b=Board();int gold=b.Gold;
            foreach(int price in new[]{0,50,100,200,400})
            {
                if(price>0){Assert.That(b.HexBoxPrice,Is.EqualTo(price));Assert.That(b.BuyHexBox(),Is.True);}
                Assert.That(b.OpenHexBox(),Is.True);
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
