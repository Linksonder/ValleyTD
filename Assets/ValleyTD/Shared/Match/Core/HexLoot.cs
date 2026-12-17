using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public static class HexPieces
    {
        public const int VariantCount=18;
        public const float SingleHexShopChance=.25f;
        static readonly Vector2Int[][] Shapes={
            new[]{new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(2,0),new Vector2Int(3,0)},
            new[]{new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(1,1),new Vector2Int(2,1)},
            new[]{new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1)}
        };
        public static string Name(int variant)=>variant<0||variant>=VariantCount?"Choose a piece":new[]{"Line · 4 hexes","Zigzag · 4 hexes","Cross · 5 hexes"}[variant/6];
        public static Vector2Int[] Offsets(int variant)
        {
            if(variant<0||variant>=VariantCount)return Array.Empty<Vector2Int>();
            return Shapes[variant/6].Select(p=>{for(int i=0;i<variant%6;i++)p=new Vector2Int(-p.y,p.x+p.y);return p;}).ToArray();
        }
        public static Vector2Int[] Coordinates(int variant,Vector2Int anchor)
        {
            int r=anchor.y-(anchor.x-(anchor.x&1))/2;
            return Offsets(variant).Select(p=>{int q=anchor.x+p.x;return new Vector2Int(q,r+p.y+(q-(q&1))/2);}).ToArray();
        }
        public static int Price(int opened)=>opened<=0?0:opened>=27?int.MaxValue:(int)(50L<<(opened-1));
    }
    public sealed partial class BoardSimulation
    {
        // Bot-only terrain reserve. One single hex per cell in the original gift shape.
        private readonly System.Collections.Generic.Queue<HexEmpowerment> botGiftHexes = new System.Collections.Generic.Queue<HexEmpowerment>();
        internal int BotGiftHexes => botGiftHexes.Count;

        internal bool ClaimBotGift()
        {
            if (Eliminated || HexBoxPending || GiftsClaimed >= GiftsGranted) return false;
            if (!MazeRules.enabled) return ClaimGift();
            int variant = random.Next(HexPieces.VariantCount);
            int empowerment = random.Next(3);
            int empoweredCell = random.Next(HexPieces.Offsets(variant).Length);
            GiftsClaimed++;
            giftRewards.Dequeue();
            HexBoxesOpened++;
            AddBotGiftHexes(variant, (HexEmpowerment)(empowerment + 1), empoweredCell);
            Emit("gift", "bot-single-hexes", 0, null, HexPieces.Offsets(variant).Length);
            return true;
        }

        internal bool SplitBotGiftPiece()
        {
            if (Eliminated || !HexBoxPending) return false;
            int option = PendingGiftChoice >= 0 ? PendingGiftChoice : 0;
            int variant = PendingHexPiece >= 0 ? PendingHexPiece : HexBoxChoices[option];
            AddBotGiftHexes(variant, MazeRules.enabled ? (HexEmpowerment)(option + 1) : HexEmpowerment.None,
                MazeRules.enabled ? GiftEmpoweredCells[option] : -1);
            if (EquippedHexIndex >= 0) { StoredHexPieces.RemoveAt(EquippedHexIndex); EquippedHexIndex = -1; }
            PendingGiftChoice = -1;
            PendingHexPiece = -1;
            HexBoxPending = false;
            HexBoxChoices = Array.Empty<int>();
            return true;
        }

        private void AddBotGiftHexes(int variant, HexEmpowerment empowerment, int empoweredCell)
        {
            for (int i = 0; i < HexPieces.Offsets(variant).Length; i++)
                botGiftHexes.Enqueue(i == empoweredCell ? empowerment : HexEmpowerment.None);
        }

        internal bool CanPlaceBotGiftHex(int cell) => !Eliminated && !GiftBlocking && botGiftHexes.Count > 0 &&
            cell >= 0 && cell < Heights.Length && !Towers[cell] && Mathf.Approximately(Heights[cell], 1) && CanRaise(cell);

        internal bool PlaceBotGiftHex(int cell)
        {
            if (!CanPlaceBotGiftHex(cell)) return false;
            Heights[cell] += RaiseHeightIncrement;
            var empowerment = botGiftHexes.Dequeue();
            if (MazeRules.enabled) EmpoweredHexes[cell] = empowerment;
            Distances = Flow(-1);
            RebuildHordeRoute();
            RouteRevision++;
            Emit("terrain", "bot-gift-hex", 0, null, 1);
            return true;
        }
        public const int InventorySlotCount=9;
        public const int InventoryPieceCapacity=InventorySlotCount-5; // Boxes, four shard stacks, then four map pieces.
        public readonly System.Collections.Generic.List<int> StoredHexPieces=new System.Collections.Generic.List<int>();
        public int EquippedHexIndex {get;private set;}=-1;
        public bool StoreHexPiece(int variant)
        {
            if(MazeRules.enabled||Eliminated||!HexBoxPending||PendingHexPiece>=0||!HexBoxChoices.Contains(variant)||StoredHexPieces.Count>=InventoryPieceCapacity)return false;
            StoredHexPieces.Add(variant);HexBoxPending=false;HexBoxChoices=Array.Empty<int>();return true;
        }
        public bool EquipHexPiece(int index)
        {
            if(MazeRules.enabled||Eliminated||HexBoxPending||index<0||index>=StoredHexPieces.Count||!HasHexPiecePlacement(StoredHexPieces[index]))return false;
            EquippedHexIndex=index;PendingHexPiece=StoredHexPieces[index];HexBoxPending=true;
            HexBoxChoices=new[]{PendingHexPiece,PendingHexPiece,PendingHexPiece};return true;
        }
        public bool ReturnHexPiece()
        {
            if(MazeRules.enabled||EquippedHexIndex<0)return false;
            EquippedHexIndex=-1;PendingHexPiece=-1;HexBoxPending=false;HexBoxChoices=Array.Empty<int>();return true;
        }
        public int HexBoxes {get;private set;}
        public int GiftsGranted {get;private set;}
        public int GiftsClaimed {get;private set;}
        private readonly System.Collections.Generic.Queue<int> giftRewards=new System.Collections.Generic.Queue<int>();
        public void GrantGift(int boxes=1){if(!Eliminated&&boxes>0){giftRewards.Enqueue(boxes);GiftsGranted++;}}
        public bool ClaimGift(){if(MazeRules.enabled||GiftsClaimed>=GiftsGranted)return false;HexBoxes+=giftRewards.Dequeue();GiftsClaimed++;return true;}
        public bool OpenGift()
        {
            if(MazeRules.enabled)return OpenEmpoweredGift();
            if(Eliminated||GiftsClaimed>=GiftsGranted||HexBoxPending||StoredHexPieces.Count>=InventoryPieceCapacity||!Enumerable.Range(0,HexPieces.VariantCount).Any(HasHexPiecePlacement))return false;
            // Claim and open atomically: no gift box appears in the player's inventory.
            ClaimGift();return OpenHexBox();
        }
        public bool BuyHexBox(){if(MazeRules.enabled||Eliminated||Gold<HexBoxPrice)return false;Gold-=HexBoxPrice;HexBoxes++;HexBoxesBought++;return true;}
        public int HexBoxesBought {get;private set;}
        public int HexBoxesOpened {get;private set;}
        public bool HexBoxPending {get;private set;}
        public int PendingHexPiece {get;private set;}=-1;
        public int[] HexBoxChoices {get;private set;}=Array.Empty<int>();
        public int HexBoxPrice=>HexPieces.Price(HexBoxesBought+1);
        public bool OpenHexBox()
        {
            if(MazeRules.enabled||Eliminated||HexBoxPending||StoredHexPieces.Count>=InventoryPieceCapacity||HexBoxes<1)return false;
            var choices=Enumerable.Range(0,3).Select(shape=>{
                int start=random.Next(6);
                return Enumerable.Range(0,6).Select(r=>shape*6+(start+r)%6).Where(v=>HasHexPiecePlacement(v)).DefaultIfEmpty(shape*6+start).First();
            }).ToArray();
            if(!choices.Any(HasHexPiecePlacement))return false;
            int price=0;HexBoxes--;HexBoxesOpened++;HexBoxPending=true;PendingHexPiece=-1;HexBoxChoices=choices;
            Emit("purchase","hex-box",-price);return true;
        }
        public bool ChooseHexPiece(int variant)
        {
            if(MazeRules.enabled||!HexBoxPending||PendingHexPiece>=0||!HexBoxChoices.Contains(variant)||!HasHexPiecePlacement(variant))return false;
            PendingHexPiece=variant;return true;
        }
        public int[] HexPieceCells(int variant,int anchor)
        {
            if(anchor<0||anchor>=Heights.Length)return Array.Empty<int>();
            var at=Definition.Cells[anchor];
            return HexPieces.Coordinates(variant,new Vector2Int(at.x,at.y)).Select(p=>Definition.Index(p.x,p.y)).ToArray();
        }
        public bool CanPlaceHexPiece(int anchor)
        {
            if(!HexBoxPending||PendingHexPiece<0)return false;
            return CanPlaceHexPiece(PendingHexPiece,anchor);
        }
        public bool HasHexPiecePlacement(int variant)=>Enumerable.Range(0,Heights.Length).Any(c=>CanPlaceHexPiece(variant,c));
        public bool CanPlaceHexPiece(int variant,int anchor)
        {
            var cells=HexPieceCells(variant,anchor);
            if(cells.Length==0||cells.Any(c=>c<0||Towers[c]||Definition.Cells[c].river||c==SpawnCell||c==GoalCell||(!Definition.FixedPortalRoute&&Definition.Portals.Contains(c))||!Mathf.Approximately(Heights[c],1)))return false;
            if(Minions.Any(m=>m.hp>0&&cells.Any(c=>m.cell==c||TouchesHex(m.position,c,m.groundRadius))))return false;
            var originalHeights=cells.Select(c=>Heights[c]).ToArray();
            foreach(int c in cells)Heights[c]+=RaiseHeightIncrement;
            try{var flow=Flow(-1);return flow[SpawnCell]>=0&&(Definition.FixedPortalRoute||Definition.Portals.All(p=>flow[p]>=0))&&Minions.All(m=>m.hp<=0||flow[m.cell]>=0);}
            finally{for(int i=0;i<cells.Length;i++)Heights[cells[i]]=originalHeights[i];}
        }
        public bool PlaceHexPiece(int anchor)
        {
            if(!CanPlaceHexPiece(anchor))return false;
            var placed=HexPieceCells(PendingHexPiece,anchor);
            foreach(int c in placed)Heights[c]+=RaiseHeightIncrement;
            if(MazeRules.enabled&&PendingGiftChoice>=0)EmpoweredHexes[placed[GiftEmpoweredCells[PendingGiftChoice]]]=(HexEmpowerment)(PendingGiftChoice+1);
            PendingGiftChoice=-1;
            Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;
            Emit("terrain","hex-piece",0,null,HexPieces.Offsets(PendingHexPiece).Length);
            if(EquippedHexIndex>=0){StoredHexPieces.RemoveAt(EquippedHexIndex);EquippedHexIndex=-1;}
            HexBoxPending=false;PendingHexPiece=-1;HexBoxChoices=Array.Empty<int>();return true;
        }
    }
}

namespace ValleyTD.Match
{
    public enum HexEmpowerment { None, Power, Reach, Haste }
    [Serializable] public sealed class InventoryStack
    {
        public OfferKind item;
        public int count;
        public InventoryStack Copy()=>(InventoryStack)MemberwiseClone();
    }
    [Serializable] public sealed class MazeSettings
    {
        public bool enabled;
        public bool inventoryVisible;
        [Range(1,36)] public int capacity=9;
        [Range(1,999)] public int stackLimit=20;
        [Range(1,999)] public int normalHexPrice=5;
        [Range(0,2)] public float powerBonus=.25f,reachBonus=1f,hasteBonus=.2f;
        public int noFitGold=10;
        public MazeSettings Copy()=>(MazeSettings)MemberwiseClone();
        public void Validate()
        {
            if(capacity<1||capacity>36||stackLimit<1||stackLimit>999||normalHexPrice<1||noFitGold<0||new[]{powerBonus,reachBonus,hasteBonus}.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||v<0||v>2))throw new ArgumentException("Invalid maze inventory or empowerment settings.");
        }
    }
    public sealed partial class BoardSimulation
    {
        public MazeSettings MazeRules=>rules.maze;
        public InventoryStack[] Inventory {get;private set;}
        public HexEmpowerment[] EmpoweredHexes {get;private set;}
        public int[] GiftEmpoweredCells {get;private set;}=new int[3];
        public int PendingGiftChoice {get;private set;}=-1;
        public int GiftsSkipped {get;private set;}
        public bool GiftBlocking=>MazeRules.enabled&&(HexBoxPending||GiftsClaimed<GiftsGranted);
        void InitializeMaze(){Inventory=new InventoryStack[MazeRules.capacity];EmpoweredHexes=new HexEmpowerment[Heights.Length];}
        public int InventoryUsed=>Inventory.Count(s=>s!=null&&s.count>0);
        public bool CanStoreItem(OfferKind item)
        {
            if(!MazeRules.enabled||GiftBlocking||item!=OfferKind.RaiseHex&&!TowerProgressionSettings.IsPlayableCard(item))return false;
            var stack=Inventory.FirstOrDefault(s=>s!=null&&s.item==item);
            return stack!=null?stack.count<MazeRules.stackLimit:InventoryUsed<Inventory.Length;
        }
        bool BuyIntoInventory(OfferKind item,int price)
        {
            if(Eliminated||Gold<price||!CanStoreItem(item))return false;
            var stack=Inventory.FirstOrDefault(s=>s!=null&&s.item==item);
            if(stack==null){stack=new InventoryStack{item=item};Inventory[Array.FindIndex(Inventory,s=>s==null)]=stack;}
            stack.count++;Gold-=price;Emit("purchase",item.ToString(),-price);return true;
        }
        public int NormalHexesBought {get;private set;}
        public const int DestroyHexPrice=0;
        public bool CanDestroyHex(int cell)=>MazeRules.enabled&&!Eliminated&&!GiftBlocking&&Gold>=DestroyHexPrice&&cell>=0&&cell<Heights.Length&&!Towers[cell]&&!Definition.Cells[cell].river&&cell!=SpawnCell&&cell!=GoalCell&&!Definition.Portals.Contains(cell)&&Heights[cell]>1.01f;
        public bool DestroyHex(int cell)
        {
            if(!CanDestroyHex(cell))return false;
            Heights[cell]=1;EmpoweredHexes[cell]=HexEmpowerment.None;Gold-=DestroyHexPrice;
            Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;Emit("purchase","destroy-hex",-DestroyHexPrice);return true;
        }
        public int NormalHexPrice=>NormalHexesBought<int.MaxValue?NormalHexesBought+1:int.MaxValue;
        public bool CanBuyPlaceNormalHex(int cell)=>MazeRules.enabled&&!Eliminated&&!GiftBlocking&&Gold>=NormalHexPrice&&NormalHexesBought<int.MaxValue&&cell>=0&&cell<Heights.Length&&!Definition.Cells[cell].river&&Mathf.Approximately(Heights[cell],1)&&CanRaise(cell);
        public bool BuyPlaceNormalHex(int cell)
        {
            if(!CanBuyPlaceNormalHex(cell))return false;
            int price=NormalHexPrice;
            Heights[cell]+=RaiseHeightIncrement;Gold-=price;NormalHexesBought++;Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;Emit("purchase","normal-hex",-price);return true;
        }
        public bool BuyNormalHex()
        {
            if(NormalHexesBought==int.MaxValue||!BuyIntoInventory(OfferKind.RaiseHex,NormalHexPrice))return false;
            NormalHexesBought++;return true;
        }
        public bool CanPlaceInventory(int slot,int cell)
        {
            if(!MazeRules.enabled||GiftBlocking||slot<0||slot>=Inventory.Length||Inventory[slot]==null||cell<0||cell>=Heights.Length)return false;
            return Inventory[slot].item==OfferKind.RaiseHex?Mathf.Approximately(Heights[cell],1)&&!Definition.Cells[cell].river&&CanRaise(cell):CanBuild(cell);
        }
        public bool PlaceInventory(int slot,int cell)
        {
            if(!CanPlaceInventory(slot,cell))return false;
            var stack=Inventory[slot];
            if(stack.item==OfferKind.RaiseHex){Heights[cell]+=RaiseHeightIncrement;Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;}
            else {var form=Progression.Card(stack.item);if(form==null)return false;ApplyProgression(form,cell);}
            if(--stack.count==0)Inventory[slot]=null;
            Emit("inventory-place",stack.item.ToString());return true;
        }
        bool OpenEmpoweredGift()
        {
            if(Eliminated||GiftsClaimed>=GiftsGranted||HexBoxPending)return false;
            var fitting=Enumerable.Range(0,HexPieces.VariantCount).Where(HasHexPiecePlacement).ToArray();
            GiftsClaimed++;giftRewards.Dequeue();
            if(fitting.Length==0){GiftsSkipped++;Gold+=MazeRules.noFitGold;Emit("gift-fallback","no-space",MazeRules.noFitGold);return true;}
            var order=new[]{0,1,2};for(int i=2;i>0;i--){int j=random.Next(i+1);int t=order[i];order[i]=order[j];order[j]=t;}
            HexBoxChoices=new int[3];GiftEmpoweredCells=new int[3];
            for(int i=0;i<3;i++)
            {
                var candidates=fitting.Where(v=>v/6==order[i]).ToArray();if(candidates.Length==0)candidates=fitting;
                HexBoxChoices[i]=candidates[random.Next(candidates.Length)];GiftEmpoweredCells[i]=random.Next(HexPieces.Offsets(HexBoxChoices[i]).Length);
            }
            HexBoxesOpened++;HexBoxPending=true;PendingHexPiece=-1;PendingGiftChoice=-1;return true;
        }
        public bool ChooseGiftPiece(int option)
        {
            if(!MazeRules.enabled||!HexBoxPending||PendingHexPiece>=0||option<0||option>2||!HasHexPiecePlacement(HexBoxChoices[option]))return false;
            PendingGiftChoice=option;PendingHexPiece=HexBoxChoices[option];return true;
        }
        public float EmpowerDamage(int cell)=>EmpoweredHexes[cell]==HexEmpowerment.Power?MazeRules.powerBonus:0;
        public float EmpowerRange(int cell)=>EmpoweredHexes[cell]==HexEmpowerment.Reach?MazeRules.reachBonus:0;
        public float EmpowerSpeed(int cell)=>EmpoweredHexes[cell]==HexEmpowerment.Haste?MazeRules.hasteBonus:0;
        public int AttackRange(int cell)=>HexRange.Empowered(Progression.Find(TowerKinds[cell])?.range??TowerStats.Range(TowerKinds[cell]),EmpowerRange(cell)+Mathf.RoundToInt(Modifier(cell,UpgradeStat.Range)));
        public int[] PreviewRouteAfter(int[] blocked)
        {
            if(blocked==null||blocked.Any(c=>c<0||c>=Heights.Length))return Array.Empty<int>();
            var originalHeights=blocked.Select(c=>Heights[c]).ToArray();
            foreach(int cell in blocked)Heights[cell]+=RaiseHeightIncrement;
            try
            {
                var flow=Flow(-1);if(flow[SpawnCell]<0)return Array.Empty<int>();var path=new System.Collections.Generic.List<int>();int current=SpawnCell;
                while(current!=GoalCell&&path.Count<Heights.Length){path.Add(current);current=Definition.Neighbours[current].Where(n=>flow[n]>=0&&flow[n]<flow[current]).OrderBy(n=>flow[n]).ThenBy(n=>CrowdHash(n)).DefaultIfEmpty(-1).First();if(current<0)return Array.Empty<int>();}
                path.Add(GoalCell);return path.ToArray();
            }
            finally{for(int i=0;i<blocked.Length;i++)Heights[blocked[i]]=originalHeights[i];}
        }
    }
}
