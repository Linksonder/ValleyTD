using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed class BotAgent
    {
        // Raise once in this exact order; heights come from the normal placement rules.
        private static readonly Vector2Int[] RaiseOrder =
        {
            new Vector2Int(13,10), new Vector2Int(14,10), new Vector2Int(15,9),
            new Vector2Int(16,9), new Vector2Int(17,8), new Vector2Int(19,9),
            new Vector2Int(18,10), new Vector2Int(17,10), new Vector2Int(16,11),
            new Vector2Int(15,11), new Vector2Int(14,12), new Vector2Int(13,14),
            new Vector2Int(14,14), new Vector2Int(15,13), new Vector2Int(16,13),
            new Vector2Int(17,12), new Vector2Int(18,12), new Vector2Int(20,13),
            new Vector2Int(19,13), new Vector2Int(18,14), new Vector2Int(17,14),
            new Vector2Int(16,15), new Vector2Int(15,15), new Vector2Int(14,16),
            new Vector2Int(11,10), new Vector2Int(10,10), new Vector2Int(9,9),
            new Vector2Int(8,9), new Vector2Int(7,8), new Vector2Int(5,9),
            new Vector2Int(6,10), new Vector2Int(7,10), new Vector2Int(8,11),
            new Vector2Int(9,11), new Vector2Int(11,14), new Vector2Int(10,14),
            new Vector2Int(9,13), new Vector2Int(8,13), new Vector2Int(7,12),
            new Vector2Int(6,12), new Vector2Int(4,13), new Vector2Int(5,13),
            new Vector2Int(6,14), new Vector2Int(7,14), new Vector2Int(8,15),
            new Vector2Int(9,15)
        };
        private int nextRaise;

        private int NextRaiseCell(BoardSimulation board)
        {
            while (nextRaise < RaiseOrder.Length)
            {
                var at = RaiseOrder[nextRaise];
                int cell = board.Definition.Index(at.x, at.y);
                // Missing or blocked coordinates never cause an out-of-order placement.
                if (cell < 0 || board.Heights[cell] <= 1.01f) return cell;
                nextRaise++;
            }
            return -1;
        }

        private static System.Collections.Generic.IEnumerable<int> PlannedCells(BoardSimulation board) =>
            RaiseOrder.Select(at => board.Definition.Index(at.x, at.y)).Where(cell => cell >= 0);
        private readonly System.Random random;
        private double defenseGold, summonGold;
        private int observedGold;
        private double defenseShare = .90;

        private static double DefenseShare(WaveStatistics wave)
        {
            if (wave == null || wave.MinionCount == 0) return .90;
            if (wave.Leaks > 0) return 1;
            if (wave.FurthestProgress >= .85f) return .95;
            if (wave.FurthestProgress >= .65f) return .90;
            if (wave.FurthestProgress >= .40f) return .80;
            return .70;
        }

        public BotAgent(int seed){random=new System.Random(seed);}
        public void Think(MatchEngine engine,int player)
        {
            var board=engine.Boards[player];
            int earned = board.Gold - observedGold;
            double share = DefenseShare(board.LastWaveStats);
            if (share != defenseShare)
            {
                // Reassign saved gold too, so a leak immediately stops summons.
                defenseShare = share;
                defenseGold = board.Gold * share;
                summonGold = board.Gold - defenseGold;
            }
            else if (earned > 0)
            {
                defenseGold += earned * share;
                summonGold += earned * (1 - share);
            }
            observedGold = board.Gold;
            if(engine.CanBuild)
            {
                if (board.HexBoxPending && board.SplitBotGiftPiece()) return;
                if (board.GiftsClaimed < board.GiftsGranted && board.ClaimBotGift()) return;
                // Finish a tower on the raised tile before expanding the maze again.
                int empty = PlannedCells(board).Where(board.CanBuild).DefaultIfEmpty(-1).First();
                // Opening raises are mandatory game rules; towers are unavailable until they finish.
                if (empty >= 0 && board.OpeningRaisesRemaining == 0)
                {
                    TryBuildTower(engine, player, empty);
                    // Refreshing minions also rerolls the tower shop. Keep the saved offer.
                    return;
                }
                else if (TryRaiseHex(engine, player, NextRaiseCell(board))) return;
            }
            if(defenseShare < 1 && (board.Towers.Any(t=>t)||!engine.CanBuild))
            {
                var choices=board.MinionOffers.Where(id=>{var offer=engine.SummonOffer(id);return board.StockFor(id)>0&&offer.enabled&&offer.unlockWave<=engine.Clock.Round&&offer.price<=board.Gold&&offer.price<=summonGold+0.000001;}).ToArray();
                if(choices.Length==0&&board.MinionStock.All(n=>n==0)&&board.Gold>=engine.Rules.refreshPrice)Execute(engine,player,new PlayerCommand{kind=CommandKind.RefreshMinions});
                if(choices.Length>0)Execute(engine,player,new PlayerCommand{kind=CommandKind.Summon,count=1,monsterId=choices[random.Next(choices.Length)]});
            }
        }
        private bool TryBuildTower(MatchEngine engine, int player, int cell)
        {
            var board = engine.Boards[player];
            var at = board.Definition.Cells[cell];
            if (board.MazeRules.enabled)
                for (int slot = 0; slot < board.Inventory.Length; slot++)
                {
                    var stack = board.Inventory[slot];
                    if (stack == null || board.Progression.Card(stack.item) == null || !board.CanPlaceInventory(slot, cell)) continue;
                    if (Execute(engine, player, new PlayerCommand { kind = CommandKind.PlaceInventoryItem, offer = slot, x = at.x, y = at.y })) return true;
                }
            bool hasTowerOffer = false;
            foreach (int offer in Enumerable.Range(0, board.Offers.Length).OrderBy(i => board.OfferPrice(board.Offers[i])))
            {
                var kind = board.Offers[offer];
                if (board.Sold[offer] || board.Progression.Card(kind) == null || !board.OfferUsable(kind)) continue;
                hasTowerOffer = true;
                if (board.CanApplyOffer(offer, cell) && Execute(engine, player, Buy(offer, at))) return true;
            }
            // Keep an unaffordable usable tower in the shop and save for it.
            return !hasTowerOffer && Execute(engine, player, new PlayerCommand { kind = CommandKind.Refresh });
        }

        private bool TryRaiseHex(MatchEngine engine, int player, int cell)
        {
            if (cell < 0) return false; // Plan complete, or its next coordinate is absent.
            var board = engine.Boards[player];
            var at = board.Definition.Cells[cell];
            if (board.BotGiftHexes > 0) return board.PlaceBotGiftHex(cell);
            if (board.MazeRules.enabled)
                for (int slot = 0; slot < board.Inventory.Length; slot++)
                    if (board.Inventory[slot]?.item == OfferKind.RaiseHex && board.CanPlaceInventory(slot, cell) &&
                        Execute(engine, player, new PlayerCommand { kind = CommandKind.PlaceInventoryItem, offer = slot, x = at.x, y = at.y })) return true;
            for (int offer = 0; offer < board.Offers.Length; offer++)
                if (!board.Sold[offer] && board.Offers[offer] == OfferKind.RaiseHex && board.CanApplyOffer(offer, cell) &&
                    Execute(engine, player, Buy(offer, at))) return true;
            if (board.OpeningRaisesRemaining > 0)
                return Execute(engine, player, new PlayerCommand { kind = CommandKind.Refresh });
            if (board.MazeRules.enabled)
                return board.CanBuyPlaceNormalHex(cell) && Execute(engine, player,
                    new PlayerCommand { kind = CommandKind.BuyPlaceNormalHex, x = at.x, y = at.y });
            if (board.HexBoxes > 0 && Execute(engine, player, new PlayerCommand { kind = CommandKind.OpenHexBox })) return true;
            // Legacy shop mode: roll for another single hex when none is offered.
            return board.CanRaise(cell) && Execute(engine, player, new PlayerCommand { kind = CommandKind.Refresh });
        }
        // Purchases use separate reserves; unused allocations carry over between decisions.
        private bool Execute(MatchEngine engine, int player, PlayerCommand command)
        {
            var board = engine.Boards[player];
            bool summon = command.kind == CommandKind.Summon || command.kind == CommandKind.RefreshMinions;
            int price = command.kind == CommandKind.Summon ? engine.SummonOffer(command.monsterId).price * command.count :
                command.kind == CommandKind.Buy ? board.OfferPrice(board.Offers[command.offer]) :
                (command.kind == CommandKind.Refresh||command.kind == CommandKind.RefreshMinions) ? board.RefreshCost :
                command.kind == CommandKind.BuyNormalHex || command.kind == CommandKind.BuyPlaceNormalHex ? board.NormalHexPrice : 0;
            if (price > (summon ? summonGold : defenseGold) + 0.000001) return false;
            int before = board.Gold;
            if (!engine.Execute(player, command)) return false;
            int spent = Math.Max(0, before - board.Gold);
            if (summon) summonGold -= spent; else defenseGold -= spent;
            observedGold = board.Gold;
            return true;
        }
        private static PlayerCommand Buy(int offer,BoardDefinition.Cell cell)=>new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=cell.x,y=cell.y};
    }
}
