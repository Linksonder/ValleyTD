using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    [Serializable] public sealed class BoardResumeState
    {
        public float[] heights,damage,speed;
        public TowerUpgradeState[] upgradeStates;
        public ShardUpgradeSelection upgradeSelection;
        public int upgradeRevision;
        public bool[] towers,sold;
        public TowerKind[] kinds;
        public OfferKind[] offers;
        public int[] levels,shards,blessings,traitShards,unlocked,giftCells,stored,choices,giftRewards;
        public InventoryStack[] inventory;
        public HexEmpowerment[] empowerment;
        public int gold,lives,income,hexBoxes,giftsGranted,giftsClaimed,hexBoxesOpened,pendingPiece,equipped,pendingGift,giftsSkipped;
        public bool hexPending;
        public int normalHexesBought;
        public int freeRefreshes;
        public float[] towerStunRemaining;
        public float shopRefreshRemaining=15;
        public string[] minionOffers;
        public int[] minionStock;
        public float[] runeCharges;
        public int[] runePulses;
        public int hexPlacements;
    }
    [Serializable] public sealed class RuneMark { public int damage,sourceCell; }
    public sealed class SimMinion
    {
        public string monsterId="orc";
        public int killGold=1,leakDamage=1;
        public int spawnRound;
        public bool bossReward;
        public int physicalArmor,magicResistance,auraHealAmount,deathStunRadius;
        public int sporeShieldAmount,sporeShieldRadius=2,shield;
        public float sporeShieldRemaining=4;
        public int auraHealRadius=2,healPulse;
        public float auraHealRemaining=2;
        public bool healsFromSporeborn,packWolf;
        public int packBonus;
        public int projectileShieldRadius;
        public float guardianCooldown=MonsterStats.GuardianInterval,guardianRemaining;
        public float speedAuraBonus,speedAuraApplied;
        public int speedAuraRadius=2;
        public int PhysicalArmor=>physicalArmor+packBonus;
        public int MagicResistance=>magicResistance+packBonus;
        public int id,attacker,cell,next=-1,previousCell=-1,hp=50,maxHp=50;
        public float visualScale=1;
        public int corruptionStacks;
        public readonly List<RuneMark> runes=new List<RuneMark>();
        public float speed=.9f,slowMultiplier=1,slowRemaining;
        public float MovementSpeed=>speed*(1+packBonus*.025f+speedAuraApplied)*(slowRemaining>0?slowMultiplier:1);
        public float groundRadius=.14f,lane;
        public float laneDecisionRemaining;
        public int crowdOrder;
        public Vector3 position;
        public Vector3 facingVelocity;
        public Vector3 flockBias;
        public float routeRemaining;
        internal WaveStatistics trackedWave;
        internal float peakProgress;
        public float blockedSeconds,rerouteCooldown;
        public float yaw;
    }
    public sealed class SimShot
    {
        public int id,targetId,range;
        public TowerKind kind;
        public Vector3 from,to;
        public float duration,age,remaining;
        internal TowerAttack attack;
        internal int damage,magicDamage;
        internal int sourceCell;
        internal TowerFormDefinition form;
        internal SimMinion trackingTarget;
        internal HashSet<int> hits;
    }
    public sealed class WaveStatistics
    {
        public readonly int Round;
        public readonly Dictionary<int, (long damage, int kills)> TowersByCell = new Dictionary<int, (long, int)>();
        public int MinionCount { get; private set; }
        public float FurthestProgress { get; private set; }
        public int Leaks { get; private set; }
        public long LeakedHp { get; private set; }
        private double totalProgress;
        public float AverageProgress => MinionCount == 0 ? 0 : (float)(totalProgress / MinionCount);

        internal WaveStatistics(int round) { Round = round; }

        internal void Observe(SimMinion unit, float progress)
        {
            if (unit.trackedWave != this)
            {
                unit.trackedWave = this;
                unit.peakProgress = 0;
                MinionCount++;
            }
            if (progress <= unit.peakProgress) return;
            totalProgress += progress - unit.peakProgress;
            unit.peakProgress = progress;
            FurthestProgress = Mathf.Max(FurthestProgress, progress);
        }

        internal void RecordLeak(SimMinion unit)
        {
            Observe(unit, 1f);
            Leaks++;
            LeakedHp += unit.hp;
        }
    }

    public sealed partial class BoardSimulation
    {
        public int[] PendingGiftRewards=>giftRewards.ToArray();
        public void RestoreResumeState(BoardResumeState state)
        {
            if(state==null)return;
            Array.Copy(state.heights,Heights,Heights.Length);Array.Copy(state.towers,Towers,Towers.Length);Array.Copy(state.kinds,TowerKinds,TowerKinds.Length);
            Array.Copy(state.sold,Sold,Sold.Length);Array.Copy(state.offers,Offers,Offers.Length);
            TowerLevels=state.levels;TowerShards=state.shards;Blessings=state.blessings;TowerDamageBonus=state.damage;TowerSpeedBonus=state.speed;
            if(state.upgradeStates!=null)UpgradeStates=state.upgradeStates.Select(u=>u.Copy()).ToArray();
            UpgradeSelection=state.upgradeSelection?.Copy();UpgradeRevision=state.upgradeRevision;
            TraitShards=state.traitShards;UnlockedAffinities=state.unlocked;Inventory=state.inventory;EmpoweredHexes=state.empowerment;GiftEmpoweredCells=state.giftCells;
            StoredHexPieces.Clear();StoredHexPieces.AddRange(state.stored);HexBoxChoices=state.choices;
            giftRewards.Clear();foreach(int reward in state.giftRewards)giftRewards.Enqueue(reward);
            Gold=state.gold;Lives=state.lives;Income=state.income;HexBoxes=state.hexBoxes;GiftsGranted=state.giftsGranted;GiftsClaimed=state.giftsClaimed;
            NormalHexesBought=state.normalHexesBought;
            if(state.towerStunRemaining!=null)Array.Copy(state.towerStunRemaining,TowerStunRemaining,Math.Min(state.towerStunRemaining.Length,TowerStunRemaining.Length));
            ShopRefreshRemaining=state.shopRefreshRemaining;FreeRefreshes=state.freeRefreshes;
            RuneCharges=state.runeCharges;RunePulses=state.runePulses;
            MinionOffers=state.minionOffers??Array.Empty<string>();MinionStock=state.minionStock??Array.Empty<int>();HexPlacements=state.hexPlacements;
            HexBoxesOpened=state.hexBoxesOpened;PendingHexPiece=state.pendingPiece;EquippedHexIndex=state.equipped;PendingGiftChoice=state.pendingGift;GiftsSkipped=state.giftsSkipped;HexBoxPending=state.hexPending;
            RefreshAffinity();Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;
        }
        public void RestorePeerMinions(IEnumerable<SimMinion> creatures)
        {
            foreach(var m in Minions)UnindexCrowd(m);
            Minions.Clear();waitingToEnter.Clear();priorityToEnter.Clear();
            foreach(var m in creatures){if(monsters.TryGetValue(m.monsterId,out var definition)){var stats=definition.stats;m.physicalArmor=stats.physicalArmor;m.magicResistance=stats.magicResistance;m.healsFromSporeborn=stats.healsFromSporeborn;m.packWolf=stats.packWolf;m.projectileShieldRadius=stats.projectileShieldRadius;m.speedAuraBonus=stats.speedAuraBonus;m.speedAuraRadius=stats.speedAuraRadius;m.auraHealAmount=stats.auraHealAmount;m.auraHealRadius=stats.auraHealRadius;m.deathStunRadius=stats.deathStunRadius;m.sporeShieldAmount=stats.sporeShieldAmount;m.sporeShieldRadius=stats.sporeShieldRadius;}m.crowdOrder=m.id;Spawned=Math.Max(Spawned,m.id+1);Minions.Add(m);IndexCrowd(m);}
        }
        readonly HashSet<long> openingHits=new HashSet<long>();
        readonly Dictionary<int,(float remaining,float bonus)> enemyMarks=new Dictionary<int,(float,float)>();
        public const float RaiseHeightIncrement = 0.8f;
        public readonly BoardDefinition Definition;
        public int SpawnCell { get; private set; }
        public int GoalCell { get; private set; }
        public int IncomingPortal { get; private set; }=-1;
        public int OutgoingPortal { get; private set; }=-1;
        public readonly float[] Heights;
        public readonly bool[] Towers,Sold=new bool[TowerStats.OfferCount];
        public readonly TowerKind[] TowerKinds;
        public readonly OfferKind[] Offers=new OfferKind[TowerStats.OfferCount];
        public readonly List<SimMinion> Minions=new List<SimMinion>();
        public readonly List<SimShot> Shots=new List<SimShot>();
        public const int FeedbackCapacity=128;
        public readonly List<KillFeedback> RecentKills=new List<KillFeedback>();
        public bool AllowNewSpawns {get;internal set;}=true;
        public bool RelayEscapes {get;internal set;}
        public readonly List<PortalTraveller> EscapedUnits=new List<PortalTraveller>();
        private int killFeedbackSequence;
        public int IncomePayments {get;private set;}
        public int LastIncomePayment {get;private set;}
        public string[] MinionOffers {get;private set;}=Array.Empty<string>();
        public int[] MinionStock {get;private set;}=Array.Empty<int>();
        public int HexPlacements {get;private set;}
        public int StockFor(string id){int total=0;for(int i=0;i<MinionOffers.Length;i++)if(MinionOffers[i]==id)total+=MinionStock[i];return total;}
        private const int NormalCreatureShopWeight=20;
        public bool SoloDraft { get; internal set; }
        public bool Choosing { get; private set; }

        internal void Draft()
        {
            var towers=Progression.forms.Where(f=>TowerProgressionSettings.IsPlayableCard(f.card)&&OfferUsable(f.card))
                .Select(f=>f.card).Distinct().OrderBy(_=>random.Next()).ToArray();
            var upgrades=Progression.shardUpgrades.definitions.Where(HasUpgradeTarget).ToArray();
            for(int i=0;i<Offers.Length;i++)
            {
                Sold[i]=i>=3;
                Offers[i]=towers[i%towers.Length];
            }
            if(upgrades.Length>0)Offers[1]=(OfferKind)upgrades[random.Next(upgrades.Length)].cardId;
            if(Towers.Any(t=>t))Offers[2]=OfferKind.RaiseHex;
            Choosing=true;
            ShopRevision++;
        }

        public void RollMinions(string[] pool)
        {
            var groups=pool.GroupBy(id=>monsters.TryGetValue(id,out var creature)?creature.shopTrait:-1)
                .Select(g=>new{units=g.ToArray(),weight=g.Key<0?(double)NormalCreatureShopWeight:UnlockedAffinities[g.Key]})
                .Where(g=>g.weight>0).ToArray();
            double totalWeight=groups.Sum(g=>g.weight);
            MinionOffers=groups.Length==0?Array.Empty<string>():new string[5];
            for(int slot=0;slot<MinionOffers.Length;slot++)
            {
                double roll=random.NextDouble()*totalWeight;var chosen=groups[groups.Length-1];
                foreach(var group in groups)if((roll-=group.weight)<0){chosen=group;break;}
                MinionOffers[slot]=chosen.units[random.Next(chosen.units.Length)];
            }
            MinionStock=MinionOffers.Select(_=>5).ToArray();
        }
        public int SummonPurchases {get;private set;}
        public string LastPurchasedMonster {get;private set;}
        public int Gold,Lives,Income;
        public bool IgnoreZeroLives {get;internal set;}
        public bool Eliminated { get; private set; }
        public sealed class SummonOrder { public string monsterId; public int target; }
        public int Queued=>summonQueue.Count+combatSummonQueue.Count;
        private readonly Queue<SummonOrder> summonQueue=new Queue<SummonOrder>();
        private readonly Queue<SummonOrder> combatSummonQueue=new Queue<SummonOrder>();
        public int WaveSpawnIndex;
        public int BoardId,CurrentRound;
        public float EventTime;
        public event Action<SimulationEvent> Observed;
        public event Action<int> TowerAttacked;
        public event Action<int,int,bool> TowerDamageApplied;
        public WaveStatistics CurrentStats { get; private set; }
        public WaveStatistics LastWaveStats { get; private set; }

        internal void BeginAttack()
        {
            CurrentStats = new WaveStatistics(CurrentRound);
            foreach (var unit in Minions) TrackProgress(unit);
        }

        // Survivors keep contributing during preparation until the next attack.
        internal void FinishAttack() => LastWaveStats = CurrentStats;

        private void TrackProgress(SimMinion unit)
        {
            int length = Distances[SpawnCell];
            if (length > 0) CurrentStats?.Observe(unit, Mathf.Clamp(1f - (float)Distances[unit.cell] / length, 0f, .999f));
        }
        private void Emit(string kind,string source,int amount=0,SimMinion minion=null,int count=1,int lifeLoss=0)
        {
            if(kind=="terrain"&&source=="hex-piece"||kind=="purchase"&&(source=="normal-hex"||source=="raise")||kind=="inventory-place"&&source==OfferKind.RaiseHex.ToString())HexPlacements++;
            if(Observed==null)return;
            Observed(new SimulationEvent{kind=kind,source=source,amount=amount,count=count,board=BoardId,round=CurrentRound,time=EventTime,
                monsterId=minion?.monsterId,spawnRound=minion?.spawnRound??CurrentRound,attacker=minion?.attacker??-1,gold=Gold,lives=Lives,lifeLoss=lifeLoss});
        }
        public void AddIncome(int amount){if(amount>0){IncomePayments++;LastIncomePayment=amount;}Gold+=amount;Emit("income","round",amount);}
        public void PaySummon(int price,int count,string monsterId="orc",bool combat=false,int target=-1,int incomeGain=0,int preferredSlot=-1)
        {
            int remaining=count;
            if(preferredSlot>=0&&preferredSlot<MinionOffers.Length&&MinionOffers[preferredSlot]==monsterId)
            {
                int taken=Math.Min(remaining,MinionStock[preferredSlot]);MinionStock[preferredSlot]-=taken;remaining-=taken;
            }
            for(int i=0;i<MinionOffers.Length&&remaining>0;i++)if(MinionOffers[i]==monsterId)
            {
                int taken=Math.Min(remaining,MinionStock[i]);MinionStock[i]-=taken;remaining-=taken;
            }
            SummonPurchases+=count;LastPurchasedMonster=monsterId;
            Gold-=price*count;
            var queue=combat?combatSummonQueue:summonQueue;
            for(int n=0;n<count;n++)queue.Enqueue(new SummonOrder{monsterId=monsterId,target=target});
            Income+=incomeGain*count;
            Emit("purchase","summon",-price*count,null,count);
        }
        public int SavedSummons=>summonQueue.Count;
        public float PlannedSendTimer,PlannedSendInterval;
        public bool HasCombatSummons=>combatSummonQueue.Count>0;
        public SummonOrder TakeSummon()=>HasCombatSummons?combatSummonQueue.Dequeue():summonQueue.Dequeue();
        private readonly Dictionary<string,MonsterDefinition> monsters=new Dictionary<string,MonsterDefinition>(StringComparer.Ordinal);
        public int[] Distances { get; private set; }
        public int OpeningRaisesRemaining { get; private set; }
        public int RouteRevision { get; private set; }
        public int Spawned { get; private set; }
        private readonly System.Random random;
        private readonly MatchRules rules;
        private readonly float[] cooldown;
        public readonly float[] TowerStunRemaining;
        public readonly int[] BeamTargets;
        public readonly Vector3[] BeamEnds;
        private readonly SimMinion[] laserLocks;
        private readonly Dictionary<Vector2Int,List<SimMinion>> spatial=new Dictionary<Vector2Int,List<SimMinion>>();
        private readonly Stack<List<SimMinion>> bucketPool=new Stack<List<SimMinion>>();
        private readonly Stack<SimMinion> minionPool=new Stack<SimMinion>();
        private readonly Stack<SimShot> shotPool=new Stack<SimShot>();
        private int shotId;
        private readonly Queue<int> search=new Queue<int>();
        public float WaveTimer,BotTimer;
        public BoardSimulation(BoardDefinition definition,MatchRules rules,int seed,MonsterCatalog catalog=null,bool grantStartingGift=true)
        {
            if(catalog==null)
            {
                var legacy=new MonsterDefinition();legacy.stats.healthGrowthPerWave=legacy.stats.speedGrowthPerWave=rules.orcGrowthPerRound;
                catalog=new MonsterCatalog(new[]{legacy});
            }
            foreach(var id in catalog.Ids){catalog.TryGet(id,out var entry);monsters.Add(id,entry);}
            Definition=definition;SpawnCell=definition.Spawn;GoalCell=definition.Goal;this.rules=rules;random=new System.Random(seed);Gold=rules.startingGold;Lives=rules.startingLives;Income=rules.roundIncome;
            Heights=definition.Cells.Select(c=>c.height).ToArray();Towers=definition.Cells.Select(c=>c.tower).ToArray();TowerKinds=definition.Cells.Select(c=>c.towerKind).ToArray();cooldown=new float[Heights.Length];TowerStunRemaining=new float[Heights.Length];
            BeamTargets=new int[Heights.Length];BeamEnds=new Vector3[Heights.Length];laserLocks=new SimMinion[Heights.Length];
            Distances=Flow(-1);if(Distances[definition.Spawn]<0)throw new ArgumentException("The map has no route from spawn to goal.");RebuildHordeRoute();InitializeProgression();InitializeMaze();OpeningRaisesRemaining=0;if(grantStartingGift)GrantGift();Roll();
        }
        private bool Walkable(int cell,int blocked)=>cell!=blocked&&!Towers[cell]&&(!Definition.Cells[cell].river||Definition.Cells[cell].crossing)&&Mathf.Approximately(Heights[cell],1f);
        private int[] Flow(int blocked)
        {
            int[] distances=Enumerable.Repeat(-1,Heights.Length).ToArray();search.Clear();
            if(!Walkable(GoalCell,blocked))return distances;
            distances[GoalCell]=0;search.Enqueue(GoalCell);
            while(search.Count>0){int cell=search.Dequeue();foreach(int next in Definition.Neighbours[cell])if(distances[next]<0&&Walkable(next,blocked)){distances[next]=distances[cell]+1;search.Enqueue(next);}}
            return distances;
        }
        public void Eliminate()
        {
            if(IgnoreZeroLives||Eliminated)return;
            Eliminated=true;Lives=0;
            foreach(var m in Minions)UnindexCrowd(m);
            Minions.Clear();waitingToEnter.Clear();priorityToEnter.Clear();
            summonQueue.Clear();combatSummonQueue.Clear();
            foreach (var shot in Shots)
            {
                shot.trackingTarget = null;
                shotPool.Push(shot);
            }
            Shots.Clear();
            illumination.Clear();
            Array.Clear(BeamTargets,0,BeamTargets.Length);Array.Clear(laserLocks,0,laserLocks.Length);
        }
        public bool CanRaise(int cell)
        {
            if(cell<0||cell>=Heights.Length||Definition.Cells[cell].river||cell==SpawnCell||cell==GoalCell||(!Definition.FixedPortalRoute&&Definition.Portals.Contains(cell))||Heights[cell]>=1000)return false;
            if(Minions.Any(m=>m.hp>0&&(m.cell==cell||TouchesHex(m.position,cell,m.groundRadius))))return false;
            if(!Mathf.Approximately(Heights[cell],1f))return true;
            int[] proposed=Flow(cell);return proposed[SpawnCell]>=0&&(Definition.FixedPortalRoute||Definition.Portals.All(p=>proposed[p]>=0))&&Minions.All(m=>m.hp<=0||proposed[m.cell]>=0);
        }
        public bool CanBuild(int cell)=>cell>=0&&cell<Heights.Length&&!Definition.Cells[cell].river&&Heights[cell]>1.01f&&!Towers[cell];
        internal bool Pick(int slot,int cell)
        {
            if(slot<0||slot>=3||!Buy(slot,cell))return false;
            Choosing=false;
            Array.Fill(Sold,true);
            ShopPlacementActive=false;
            return true;
        }

        public bool Buy(int offer,int cell)
        {
            if(offer>=0&&offer<Offers.Length&&UpgradeOffer(Offers[offer])!=null)return ApplyShopUpgrade(offer,cell);
            if(offer>=0&&offer<Offers.Length&&Offers[offer]==OfferKind.HexBox)
            {if(Sold[offer]||PendingHexPiece>=0||!BuyHexBox())return false;Sold[offer]=true;return true;}
            if(offer>=0&&offer<Offers.Length&&IsShard(Offers[offer]))
            {
                if(!OfferUsable(Offers[offer])||Sold[offer]||Gold<OfferPrice(Offers[offer]))return false;
                int trait=ShardTrait(Offers[offer]);if(TraitShards[trait]==int.MaxValue)return false;
                Gold-=OfferPrice(Offers[offer]);TraitShards[trait]++;Sold[offer]=true;Emit("purchase",Offers[offer].ToString(),-OfferPrice(Offers[offer]));return true;
            }
            if(!CanApplyOffer(offer,cell))return false;
            int price=OfferPrice(Offers[offer]);var form=Progression.Card(Offers[offer]);
            if(form!=null)
            {
                if(SoloDraft&&!CanBuild(cell))
                {
                    Heights[cell]+=RaiseHeightIncrement;
                    Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;
                }
                ApplyProgression(form,cell);
            }
            else
            if(Offers[offer]!=OfferKind.RaiseHex){if(!CanBuild(cell))return false;Towers[cell]=true;TowerKinds[cell]=TowerStats.FromOffer(Offers[offer]);}
            else{if(!CanRaise(cell))return false;Heights[cell]+=RaiseHeightIncrement;Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;}
            Gold-=price;Sold[offer]=true;Emit("purchase",Offers[offer]==OfferKind.RaiseHex?"raise":Offers[offer].ToString(),-price);
            if(OpeningRaisesRemaining>0){OpeningRaisesRemaining--;if(OpeningRaisesRemaining==0){Roll();Emit("opening-complete","free-refresh",0);}}
            return true;
        }
        public const float ShopRefreshInterval=15;
        public float ShopRefreshRemaining {get;private set;}=ShopRefreshInterval;
        public int ShopRevision {get;private set;}
        public bool ShopPlacementActive {get;private set;}
        public void SetShopPlacement(bool active) => ShopPlacementActive=active;
        public void TickShop(float dt)
        {
            // Offers persist until manually refreshed.
        }
        public int FreeRefreshes {get;internal set;}
        public int RefreshCost=>FreeRefreshes>0?0:rules.refreshPrice;
        public bool Refresh(){int cost=RefreshCost;if(GiftBlocking||PendingHexPiece>=0||Gold<cost)return false;if(FreeRefreshes>0)FreeRefreshes--;Gold-=cost;Roll();Emit("purchase","refresh",-cost);return true;}
        private void Roll()
        {
            ShopPlacementActive=false;
            ShopRefreshRemaining=ShopRefreshInterval;ShopRevision++;
            var baseCards=Progression.forms.Where(f=>TowerProgressionSettings.IsBaseCard(f.card)).Select(f=>f.card).ToList();
            // Reserve one slot for finished towers, shards and hex offers.
            var starters=Enumerable.Range(0,Offers.Length-1).Select(_=>baseCards[random.Next(baseCards.Count)]).ToList();
            var extras=Progression.forms.Where(f=>TowerProgressionSettings.IsPlayableCard(f.card)&&!TowerProgressionSettings.IsBaseCard(f.card)&&UnlockedAffinities[f.trait]>=f.affinityRequired).Select(f=>f.card).ToArray();
            if(starters.Count<Offers.Length)starters.Add(extras.Length>0?extras[random.Next(extras.Length)]:baseCards[random.Next(baseCards.Count)]);
            var upgradeRules=Progression.shardUpgrades;
            var upgradePool=upgradeRules.definitions.Where(HasUpgradeTarget).ToArray();
            if(upgradePool.Length>0&&random.NextDouble()<upgradeRules.upgradeOfferChance)
            {
                double Weight(ShardUpgradeDefinition d)=>d.weight*(d.tier==UpgradeTier.Special?upgradeRules.specialWeight:d.tier==UpgradeTier.Mastery?upgradeRules.legendaryWeight:1);
                double roll=random.NextDouble()*upgradePool.Sum(Weight);var chosen=upgradePool[upgradePool.Length-1];
                foreach(var entry in upgradePool)if((roll-=Weight(entry))<=0){chosen=entry;break;}
                // Keep the unlocked advanced-tower slot; upgrades replace a starter instead.
                int upgradeSlot=extras.Length>0?random.Next(starters.Count-1):starters.Count-1;
                starters[upgradeSlot]=(OfferKind)chosen.cardId;
            }
            bool hasUpgrade=starters.Any(o=>upgradeRules.Offer(o)!=null);
            if(!hasUpgrade&&!MazeRules.enabled&&random.NextDouble()<.45)starters[starters.Count-1]=OfferKind.HexBox;
            if(!hasUpgrade&&!MazeRules.enabled&&random.NextDouble()<HexPieces.SingleHexShopChance)starters[starters.Count-1]=OfferKind.RaiseHex;
            while(starters.Count<Offers.Length)starters.Add(baseCards[random.Next(baseCards.Count)]);
            for(int i=0;i<Offers.Length;i++){Sold[i]=false;Offers[i]=starters[i];}
            for(int i=Offers.Length-1;i>0;i--){int j=random.Next(i+1);var temp=Offers[i];Offers[i]=Offers[j];Offers[j]=temp;}
        }
        public SimMinion Spawn(int id,int attacker,float multiplier=1f,string monsterId="orc",int round=0,bool priority=false,bool playerAttack=false,
            int? healthOverride=null,float? speedOverride=null,float healthMultiplier=1,float visualScale=1,bool bossReward=false)
        {
            if(!monsters.TryGetValue(monsterId,out var definition))throw new ArgumentException("Unknown monster ID: "+monsterId);
            var stats=definition.stats;var attack=definition.multiplayer;bool assault=playerAttack&&attack.useAttackStats;
            float growth=rules.waves.enabled&&rules.waves.useProgression?rules.waves.progressionStatGrowthMultiplier:1f;
            float hpScale=round>0?Mathf.Pow(1f+stats.healthGrowthPerWave*growth,round-1):multiplier;
            float speedScale=round>0?Mathf.Pow(1f+stats.speedGrowthPerWave*growth,round-1):multiplier;
            if(rules.waves.enabled&&rules.waves.useProgression){hpScale=WavePlanner.ProgressionHealthScale(rules.waves,round);speedScale=WavePlanner.ProgressionSpeedScale(rules.waves,round);}
            var minion=minionPool.Count>0?minionPool.Pop():new SimMinion();minion.id=id;minion.attacker=attacker;minion.cell=SpawnCell;minion.next=-1;
            minion.maxHp=healthOverride??(int)Math.Max(1,Math.Min(1000000000d,Math.Round((assault?attack.attackHealth:stats.health)*(double)hpScale)));
            minion.maxHp=(int)Math.Min(1000000000d,minion.maxHp*(double)healthMultiplier);minion.visualScale=visualScale;
            minion.hp=minion.maxHp;
            minion.projectileShieldRadius=stats.projectileShieldRadius;minion.guardianCooldown=MonsterStats.GuardianInterval;minion.guardianRemaining=0;
            minion.speedAuraBonus=stats.speedAuraBonus;minion.speedAuraRadius=stats.speedAuraRadius;minion.speedAuraApplied=0;
            minion.packWolf=stats.packWolf;minion.packBonus=0;minion.shield=0;minion.sporeShieldRemaining=4;minion.sporeShieldAmount=stats.sporeShieldAmount;minion.sporeShieldRadius=stats.sporeShieldRadius;
            minion.deathStunRadius=stats.deathStunRadius;minion.healPulse=0;minion.auraHealAmount=stats.auraHealAmount;minion.auraHealRadius=stats.auraHealRadius;minion.auraHealRemaining=2;
            minion.physicalArmor=stats.physicalArmor;minion.magicResistance=stats.magicResistance;minion.healsFromSporeborn=stats.healsFromSporeborn;
            minion.speed=speedOverride??(assault?attack.attackSpeed:stats.speed)*speedScale;
            minion.corruptionStacks=0;minion.runes.Clear();minion.slowMultiplier=1;minion.slowRemaining=0;minion.monsterId=monsterId;minion.bossReward=bossReward;minion.killGold=bossReward?50:assault?attack.attackKillGold:stats.killGold;minion.leakDamage=assault?attack.attackLeakDamage:stats.leakDamage;
            minion.spawnRound=round>0?round:CurrentRound;
            minion.position=Definition.Ground(SpawnCell);minion.yaw=0;minion.facingVelocity=Vector3.zero;minion.flockBias=Vector3.zero;minion.blockedSeconds=0;minion.rerouteCooldown=0;minion.groundRadius=stats.groundRadius;
            minion.trackedWave=null;
            minion.previousCell=-1;minion.crowdOrder=Spawned++;minion.lane=0;minion.laneDecisionRemaining=0;
            (priority?priorityToEnter:waitingToEnter).Enqueue(minion);AdmitHorde();return minion;
        }
        private void TickGuardianShields(float dt)
        {
            foreach(var guardian in Minions)
            {
                if(guardian.hp<=0||guardian.projectileShieldRadius<=0)continue;
                guardian.guardianRemaining=Math.Max(0,guardian.guardianRemaining-dt);guardian.guardianCooldown-=dt;
                while(guardian.guardianCooldown<=0)
                {
                    guardian.guardianRemaining=Math.Max(0,MonsterStats.GuardianDuration+guardian.guardianCooldown);
                    guardian.guardianCooldown+=MonsterStats.GuardianInterval;
                }
            }
        }
        private readonly List<SimMinion> activeGuardians=new List<SimMinion>();
        private bool ProjectileShielded(Vector3 point)
        {
            // A previous shot in the same tick may have killed a guardian.
            foreach(var guardian in activeGuardians)
                if(guardian.hp>0&&HexRange.Contains(guardian.position,point,guardian.projectileShieldRadius))return true;
            return false;
        }
        private readonly List<SimMinion> speedAuraSources=new List<SimMinion>();
        private void TickSpeedAuras()
        {
            speedAuraSources.Clear();
            foreach(var source in Minions)if(source.hp>0&&source.speedAuraBonus>0)speedAuraSources.Add(source);
            foreach(var target in Minions)
            {
                target.speedAuraApplied=0;if(target.hp<=0)continue;
                foreach(var source in speedAuraSources)
                    if(HexRange.Contains(source.position,target.position,source.speedAuraRadius))target.speedAuraApplied=Math.Max(target.speedAuraApplied,source.speedAuraBonus);
            }
        }
        private readonly List<SimMinion> wolves=new List<SimMinion>();
        private void TickWolfPacks()
        {
            wolves.Clear();
            foreach(var unit in Minions)
            {
                unit.packBonus=0;
                if(unit.packWolf&&unit.hp>0)wolves.Add(unit);
            }
            foreach(var wolf in wolves)
            {
                foreach(var other in wolves)
                {
                    if(other==wolf)continue;
                    int distance=HexRange.Distance(wolf.position,other.position);
                    if(distance<=2)wolf.packBonus+=distance<=1?2:1;
                    if(wolf.packBonus>=6){wolf.packBonus=6;break;}
                }
            }
        }
        private void TickSporeShields(float dt)
        {
            foreach(var wizard in Minions)
            {
                if(wizard.hp<=0||wizard.sporeShieldAmount<=0)continue;
                wizard.sporeShieldRemaining-=dt;if(wizard.sporeShieldRemaining>0)continue;
                wizard.sporeShieldRemaining=4;
                SimMinion target=null;
                foreach(var candidate in Minions)
                    if(candidate.hp>0&&candidate.shield==0&&HexRange.Contains(wizard.position,candidate.position,wizard.sporeShieldRadius)&&
                        (target==null||(long)candidate.hp*target.maxHp<(long)target.hp*candidate.maxHp))target=candidate;
                if(target!=null)target.shield=wizard.sporeShieldAmount;
            }
        }
        private readonly List<SimMinion> healingSources=new List<SimMinion>();
        private void TickHealingAuras(float dt)
        {
            healingSources.Clear();
            foreach(var m in Minions)if(m.hp>0&&m.auraHealAmount>0)healingSources.Add(m);
            foreach(var target in Minions)
            {
                target.auraHealRemaining=Math.Max(0,target.auraHealRemaining-dt);
                if(target.hp<=0||target.auraHealRemaining>0)continue;
                int heal=0;SimMinion healer=null;
                foreach(var source in healingSources)
                    if(source.auraHealAmount>heal&&HexRange.Contains(source.position,target.position,source.auraHealRadius)){heal=source.auraHealAmount;healer=source;}
                if(heal==0)continue;
                if(target.hp<target.maxHp&&healer!=null)healer.healPulse++;
                target.hp=(int)Math.Min(target.maxHp,(long)target.hp+heal);target.auraHealRemaining=2;
            }
        }
        public void Tick(float dt)
        {
            for(int cell=0;cell<TowerStunRemaining.Length;cell++)TowerStunRemaining[cell]=Math.Max(0,TowerStunRemaining[cell]-dt);
            foreach(var m in Minions)m.slowRemaining=Mathf.Max(0,m.slowRemaining-dt);
            TickGuardianShields(dt);TickWolfPacks();TickSpeedAuras();MoveHorde(dt);
            TickHealingAuras(dt);TickSporeShields(dt);
            TickRuneWaves(dt);TickArcaneTimers(dt);TickTowerResources(dt);TickPoison(dt);TickCorruption(dt);
            foreach(int id in enemyMarks.Keys.ToArray()){var mark=enemyMarks[id];if(mark.remaining<=dt)enemyMarks.Remove(id);else enemyMarks[id]=(mark.remaining-dt,mark.bonus);}
            TickIllumination(dt);
            TickBlessings(dt);
            foreach(var bucket in spatial.Values){bucket.Clear();bucketPool.Push(bucket);}spatial.Clear();
            activeGuardians.Clear();
            foreach(var m in Minions)
            {
                if(m.guardianRemaining>0&&m.hp>0)activeGuardians.Add(m);
                var key=Bucket(m.position);if(!spatial.TryGetValue(key,out var bucket)){bucket=bucketPool.Count>0?bucketPool.Pop():new List<SimMinion>();spatial.Add(key,bucket);}bucket.Add(m);
            }
            AdvanceShots(dt);
            TickTowerAttacks(dt);
            for(int i=Minions.Count-1;i>=0;i--)if(Minions[i].hp==0){var m=Minions[i];UnindexCrowd(m);Minions.RemoveAt(i);minionPool.Push(m);}
        }

        private static Vector2Int Bucket(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/2f),Mathf.FloorToInt(p.z/2f));
        private static float FlatDistanceSquared(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
        private void Damage(SimMinion victim,int amount,int sourceCell,TowerFormDefinition form=null,int magic=0,bool inscription=false)
        {
            if(victim.hp<=0)return;
            int sourceTrait=(form??Progression.Find(TowerKinds[sourceCell]))?.trait??-1;
            if(victim.healsFromSporeborn&&sourceTrait==3)
            {
                victim.hp=(int)Math.Min(victim.maxHp,(long)victim.hp+Math.Max(0,amount)+Math.Max(0,magic));return;
            }
            bool attackHit=form!=null;
            if(attackHit&&Modifier(sourceCell,UpgradeStat.OpeningShot)>0&&openingHits.Add(((long)sourceCell<<32)|(uint)victim.id))amount=Mathf.RoundToInt(amount*(1+Modifier(sourceCell,UpgradeStat.OpeningShot)));
            if(enemyMarks.TryGetValue(victim.id,out var mark)&&mark.remaining>0)amount=Mathf.RoundToInt(amount*(1+mark.bonus)*(1+Modifier(sourceCell,UpgradeStat.MarkedDamage)));
            if(attackHit&&Modifier(sourceCell,UpgradeStat.Mark)>0)enemyMarks[victim.id]=(Progression.shardUpgrades.definitions.First(d=>d.id=="holy_mark").duration*(1+Modifier(sourceCell,UpgradeStat.EffectDuration)),Modifier(sourceCell,UpgradeStat.Mark));
            amount=Mathf.RoundToInt(amount*IlluminationDamageMultiplier(victim.position,sourceCell));
            if(attackHit)OnAttackHit(victim,amount,sourceCell,form);
            amount=MonsterStats.ReduceDamage(amount,sourceTrait==2?victim.MagicResistance:victim.PhysicalArmor);
            float execute=Mathf.Clamp01(Modifier(sourceCell,UpgradeStat.Execute))*(victim.bossReward?.5f:1f);
            if(amount>0&&victim.hp-amount<=victim.maxHp*execute)amount=victim.hp;
            int runesBefore=victim.runes.Count;
            RuneMark rune=null;
            if((form??Progression.Find(TowerKinds[sourceCell]))?.trait!=2&&amount>0&&victim.runes.Count>0){rune=victim.runes[0];victim.runes.RemoveAt(0);}
            DealTowerDamage(victim,amount,sourceCell,false,runesBefore);
            // Direct magic damage bypasses Damage(), so Rune damage cannot consume another Rune.
            if(rune!=null&&victim.hp>0)DealTowerDamage(victim,rune.damage,sourceCell,false,runesBefore,true);
            if(magic>0&&victim.hp>0)DealTowerDamage(victim,magic,sourceCell,false,runesBefore,true);
            if(inscription&&victim.hp>0)InscribeRune(victim,sourceCell);
        }
        private void DealTowerDamage(SimMinion victim,int amount,int sourceCell,bool corruption=false,int runesBefore=0,bool magicDamage=false)
        {
            if(magicDamage||corruption)amount=MonsterStats.ReduceDamage(amount,victim.MagicResistance);
            if(victim.hp<=0||amount<=0)return;
            int absorbed=Math.Min(victim.shield,amount);victim.shield-=absorbed;amount-=absorbed;
            int applied=Mathf.Min(victim.hp,amount);
            victim.hp=Mathf.Max(0,victim.hp-amount);
            if(!corruption&&applied>0&&victim.hp>0)ApplyCorruption(victim,sourceCell);
            if(victim.hp==0&&Math.Max(runesBefore,victim.runes.Count)>0&&AppliedUpgrade(sourceCell,"spell_resonance") is ShardUpgradeDefinition resonance)
            {
                var state=UpgradeStates[sourceCell];
                if(state.resonanceStored<resonance.maximum)
                {
                    state.resonanceStored++;
                    state.resonanceCollected++;
                    state.resonanceOrigin=victim.position;
                }
            }
            if(applied>0 && CurrentStats!=null)
            {
                var totals=CurrentStats.TowersByCell;
                totals.TryGetValue(sourceCell,out var tower);
                totals[sourceCell]=(tower.damage+applied,tower.kills+(victim.hp==0?1:0));
                if(victim.hp==0)TrackProgress(victim);
            }
            if(applied>0)TowerDamageApplied?.Invoke(sourceCell,applied,victim.hp==0);
            if(victim.hp==0){
                if(victim.deathStunRadius>0)for(int cell=0;cell<Towers.Length;cell++)
                    if(Towers[cell]&&HexRange.Contains(victim.position,Definition.Cells[cell].position,victim.deathStunRadius))
                    {TowerStunRemaining[cell]=Math.Max(TowerStunRemaining[cell],1f);BeamTargets[cell]=0;}
                enemyMarks.Remove(victim.id);openingHits.RemoveWhere(key=>(uint)key==(uint)victim.id);OnTowerKill(sourceCell);
            if(RecentKills.Count==FeedbackCapacity)RecentKills.RemoveAt(0);RecentKills.Add(new KillFeedback{sequence=++killFeedbackSequence,amount=victim.killGold,position=victim.position,size=victim.visualScale,blastRadius=victim.deathStunRadius,bossReward=victim.bossReward});Gold+=victim.killGold;Emit("kill",victim.attacker<0?"computer":"player",victim.killGold,victim);}
        }
    }
    public sealed class MatchEngine
    {
        public readonly MatchRules Rules;
        public readonly BoardSimulation[] Boards;
        public readonly bool[] Bots;
        // A null mask preserves standalone callers. Network peers only step owned boards.
        public bool[] SimulatedBoards { get; set; }
        public bool Simulates(int board)=>SimulatedBoards==null||SimulatedBoards[board];
        public event Action<int,string,int,float> SummonDispatched;
        public event Action<int,PortalTraveller> UnitEscaped;
        public void ReceiveSummon(int target,int attacker,string monsterId,int round,float multiplier)
        {
            if(Simulates(target)&&!Boards[target].Eliminated)
                Boards[target].Spawn(++minionId,attacker,multiplier,monsterId,round,true,true);
        }
        public void ReceiveTraveller(int target,PortalTraveller unit)
        {
            if(!Simulates(target)||Boards[target].Eliminated)return;
            var continued=Boards[target].Spawn(++minionId,unit.attacker,monsterId:unit.monsterId,round:unit.spawnRound,healthOverride:unit.maxHp,speedOverride:unit.speed,visualScale:unit.visualScale);
            continued.bossReward=unit.bossReward;continued.guardianCooldown=unit.guardianCooldown;continued.guardianRemaining=unit.guardianRemaining;continued.shield=unit.shield;continued.sporeShieldRemaining=unit.sporeShieldRemaining;continued.hp=unit.hp;continued.killGold=unit.killGold;continued.leakDamage=unit.leakDamage;continued.slowMultiplier=unit.slowMultiplier;continued.slowRemaining=unit.slowRemaining;
        }
        public readonly PhaseClock Clock;
        public int[] Targets { get; private set; }
        public int TotalSpawned=>Boards.Sum(b=>b.Spawned);
        private readonly PortalRingPlanner planner;
        private readonly BotAgent[] agents;
        private int minionId;
        private readonly string[] waveTypes;
        private readonly MonsterCatalog catalog;
        public bool Finished { get; private set; }
        public int Winner { get; private set; }=-1;
        public WavePlan CurrentWave { get; private set; }
        private int plannedSpawn;
        private float combatElapsed;
        public MatchEngine(BoardDefinition definition,bool[] bots,MatchRules settings,MonsterCatalog catalog=null,int startRound=1,bool soloDraft=false)
        {
            if(bots==null||bots.Length<1||bots.Length>6)throw new ArgumentException("Matches need 1 to 6 players.");
            Rules=settings.Copy();Rules.Validate();Bots=(bool[])bots.Clone();planner=new PortalRingPlanner(Rules.seed);Targets=bots.Length==1?new[]{-1}:planner.Next(bots.Length);
            this.catalog=catalog;
            if(Rules.waves.enabled&&catalog==null)throw new ArgumentException("Budgeted waves require a catalog.");
            waveTypes=catalog?.Ids??new[]{"orc"};
            if(!waveTypes.Contains("orc"))throw new ArgumentException("Catalog must contain orc for the existing summon action.");
            Boards=new BoardSimulation[bots.Length];agents=new BotAgent[bots.Length];
            for(int i=0;i<bots.Length;i++){Boards[i]=new BoardSimulation(definition,Rules,unchecked(Rules.seed+i*7919),catalog,grantStartingGift:!soloDraft||bots.Length>1){BoardId=i,CurrentRound=startRound-1,IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting&&bots[i],RelayEscapes=bots.Length>1};if(bots[i])agents[i]=new BotAgent(unchecked(Rules.seed+i*3571));}
            if(soloDraft&&Boards.Length==1)
            {
                Rules.towerProgression.shardUpgrades.upgradeAffinity[0]=1;
                Boards[0].SoloDraft=true;
                Boards[0].Draft();
            }
            int paidRound=startRound-1;
            foreach(var b in Boards)b.AddIncome(b.Income);
            Clock=new PhaseClock(Rules,startRound);UpdateSpawnWindow();Clock.Changed+=phase=>
            {
                UpdateSpawnWindow();
                if(definition.Portals.Length==6&&phase==RoundPhase.PortalRotation)RotateTargets();
                foreach(var b in Boards){b.CurrentRound=Clock.Round;b.EventTime=Clock.Elapsed;}

                if(Clock.Round!=paidRound)
                {
                    paidRound=Clock.Round;
                    foreach(var b in Boards)if(!b.Eliminated&&(b.Lives>0||b.IgnoreZeroLives))b.AddIncome(b.Income);
                }
                if(phase==RoundPhase.Rest)foreach(var b in Boards){b.FinishAttack();b.ResetUpgradeCombat();}
                if(phase==RoundPhase.Combat)foreach(var b in Boards){b.ResetUpgradeCombat();b.WaveTimer=0;b.WaveSpawnIndex=0;b.PlannedSendTimer=0;b.PlannedSendInterval=Rules.combatSeconds/Math.Max(1,b.SavedSummons);}
                if(phase==RoundPhase.Combat)
                {
                    combatElapsed=0;plannedSpawn=0;var entry=Clock.Entry;
                    if(entry?.kind!=StageRoundKind.Gift)foreach(var b in Boards)b.BeginAttack();
                    if(!Boards[0].SoloDraft&&entry!=null&&entry.reward==StageReward.HexBox)foreach(var b in Boards)b.GrantGift(entry.rewardCount);
                    CurrentWave=entry!=null&&(entry.kind==StageRoundKind.Gift)?new WavePlan{spawns=Array.Empty<WaveSpawn>()}:
                        entry!=null&&entry.kind==StageRoundKind.Boss?new WavePlan{spawns=new[]{new WaveSpawn{monsterId="orc"}}}:
                        Rules.waves.enabled?WavePlanner.Generate(catalog,Rules.waves,Rules.seed,entry?.wave??Clock.Round,entry?.seconds??Rules.combatSeconds):null;
                }
            };
            if(Rules.waves.useStages&&Clock.Round==0)CurrentWave=new WavePlan{spawns=Array.Empty<WaveSpawn>()};
            UpdatePortalRoutes();
            foreach(var board in Boards)RollMinions(board);
        }
        private void UpdateSpawnWindow()
        {
            bool open=Clock.Phase==RoundPhase.Combat&&(!Rules.waves.useStages||Clock.Entry?.kind==StageRoundKind.Attack||Clock.Entry?.kind==StageRoundKind.Boss);
            foreach(var board in Boards)board.AllowNewSpawns=open;
        }
        private void UpdatePortalRoutes()
        {
            for(int i=0;i<Boards.Length;i++)
            {
                if(Boards[i].Definition.Portals.Length!=6||Boards[i].Eliminated)continue;
                if(Boards[i].Definition.FixedPortalRoute)
                {
                    if(Boards[i].IncomingPortal<0)Boards[i].SetPortalRoute(3,1);
                    continue;
                }
                int slot=PortalRingLayout.SlotForPlayer(i,Targets,Clock.Round);
                int entrance=PortalRingLayout.Incoming(slot);
                int exit=PortalRingLayout.Outgoing(slot);
                Boards[i].SetPortalRoute(entrance,exit);
            }
        }
        private void RotateTargets()
        {
            var active=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
            Targets=Enumerable.Repeat(-1,Boards.Length).ToArray();
            if(active.Length<2){UpdatePortalRoutes();return;}
            var links=planner.Next(active.Length);
            for(int n=0;n<active.Length;n++)Targets[active[n]]=active[links[n]];
            if(Rules.waves.useStages&&Clock.Round==0)CurrentWave=new WavePlan{spawns=Array.Empty<WaveSpawn>()};
            UpdatePortalRoutes();
        }
        public System.Collections.Generic.IReadOnlyList<string> SummonIds=>waveTypes;
        public bool CanBuild=>!Finished;
        public bool CombatPaused => !Finished && (Boards[0].SoloDraft ? Boards[0].Choosing :
            Rules.waves.useStages && Clock.Phase == RoundPhase.Combat && Clock.Entry?.kind == StageRoundKind.Gift);
        public float OrcMultiplier=>Mathf.Pow(1f+Rules.orcGrowthPerRound,Mathf.Max(0,Clock.Round-1));
        public void EnableBot(int player)
        {
            if(player<0||player>=Boards.Length)return;if(SimulatedBoards!=null)SimulatedBoards[player]=true;Bots[player]=true;Boards[player].IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting;
            foreach(var minion in Boards[player].Minions)minionId=Math.Max(minionId,minion.id);
            if(agents[player]==null)agents[player]=new BotAgent(unchecked(Rules.seed+player*3571));
        }
        public bool Execute(int player,PlayerCommand command)
        {
            if(Finished||player<0||player>=Boards.Length||command==null||Boards[player].Eliminated||Boards[player].Lives<=0&&!Boards[player].IgnoreZeroLives)return false;var board=Boards[player];
            if(command.kind==CommandKind.SetShopPlacement)
            {
                bool active=command.count!=0;
                if(active&&(!CanBuild||board.GiftBlocking||board.PendingHexPiece>=0))return false;
                board.SetShopPlacement(active);return true;
            }
            if(board.SoloDraft)
            {
                if(command.kind!=CommandKind.Buy||!board.Choosing||!CanBuild)return false;
                return board.Pick(command.offer,board.Definition.Index(command.x,command.y));
            }
            if(board.GiftBlocking&&command.kind!=CommandKind.OpenGift&&command.kind!=CommandKind.PlaceHexPiece&&command.kind!=CommandKind.ChooseGiftPiece)return false;
            if(board.PendingHexPiece>=0&&command.kind!=CommandKind.PlaceHexPiece&&command.kind!=CommandKind.ReturnHexPiece)return false;
            switch(command.kind)
            {
                case CommandKind.BuyPlaceNormalHex:return CanBuild&&board.BuyPlaceNormalHex(board.Definition.Index(command.x,command.y));
                case CommandKind.DestroyHex:return CanBuild&&board.Trash(board.Definition.Index(command.x,command.y));
                case CommandKind.BuyNormalHex:return CanBuild&&board.BuyNormalHex();
                case CommandKind.PlaceInventoryItem:return CanBuild&&board.PlaceInventory(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.ChooseGiftPiece:return CanBuild&&board.ChooseGiftPiece(command.offer);
                case CommandKind.Buy:return CanBuild&&board.Buy(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.MovePlacedObject:return CanBuild&&board.MovePlacedObject(board.Definition.Index(command.x,command.y),command.offer);
                case CommandKind.DestroyTower:return CanBuild&&board.DestroyTower(board.Definition.Index(command.x,command.y));
                case CommandKind.Upgrade:return false; // Retired direct upgrade command.
                case CommandKind.BeginShardUpgrade:return CanBuild&&board.BeginShardUpgrade(board.Definition.Index(command.x,command.y),command.offer);
                case CommandKind.ChooseShardUpgrade:return CanBuild&&board.ChooseShardUpgrade(board.Definition.Index(command.x,command.y),command.offer,command.count);
                case CommandKind.Refresh:
                case CommandKind.RefreshMinions:
                    if(!CanBuild||board.Eliminated||!board.Refresh())return false;
                    RollMinions(board);return true;
                case CommandKind.StoreHexPiece:return CanBuild&&board.StoreHexPiece(command.offer);
                case CommandKind.EquipHexPiece:return CanBuild&&board.EquipHexPiece(command.offer);
                case CommandKind.ReturnHexPiece:return CanBuild&&board.ReturnHexPiece();
                case CommandKind.OpenGift:return CanBuild&&board.OpenGift();
                case CommandKind.ClaimGift:return CanBuild&&board.ClaimGift();
                case CommandKind.OpenHexBox:return CanBuild&&board.OpenHexBox();
                case CommandKind.ChooseHexPiece:return CanBuild&&board.ChooseHexPiece(command.offer);
                case CommandKind.PlaceHexPiece:return CanBuild&&board.PlaceHexPiece(board.Definition.Index(command.x,command.y));
                case CommandKind.Summon:

                    if(!CanBuild||command.count<1||command.count>20||board.Queued>1000-command.count)return false;
                    string monsterId=string.IsNullOrEmpty(command.monsterId)?"orc":command.monsterId;
                    if(board.MinionOffers.Length==0)RollMinions(board);
                    if(!waveTypes.Contains(monsterId)||board.StockFor(monsterId)<command.count)return false;
                    int target=Boards.Length==1?player:Targets[player];
                    if(target<0||Boards[target].Eliminated||Boards[target].Lives<=0&&!Boards[target].IgnoreZeroLives)return false;
                    var offer=SummonOffer(monsterId);
                    if(!offer.enabled||(Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round)<offer.unlockWave||(long)offer.price*command.count>board.Gold||(long)board.Income+(long)offer.incomeGain*command.count>int.MaxValue)return false;
                    bool combat=Clock.Phase==RoundPhase.Combat&&(!Rules.waves.useStages||Clock.Entry.kind==StageRoundKind.Attack||Clock.Entry.kind==StageRoundKind.Boss);
                    board.PaySummon(offer.price,command.count,monsterId,combat,combat?target:-1,offer.incomeGain,command.offer);return true;
                default:return false;
            }
        }
        private void RollMinions(BoardSimulation board)
        {
            int round=Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round;
            board.RollMinions(waveTypes.Where(id=>{var offer=SummonOffer(id);return offer.enabled&&offer.unlockWave<=round&&ShopAffinityUnlocked(board,id);}).ToArray());
        }
        private bool ShopAffinityUnlocked(BoardSimulation board,string id)
        {
            if(catalog==null||!catalog.TryGet(id,out var creature)||creature.shopTrait<0)return true;
            return board.UnlockedAffinities[creature.shopTrait]>=creature.shopAffinityRequired;
        }
        public MultiplayerMonsterOffer SummonOffer(string id)
        {
            if(Boards.Length==1)
            {
                if(catalog!=null&&catalog.TryGet(id,out var solo))return new MultiplayerMonsterOffer{enabled=solo.solo.enabled,price=solo.solo.price,incomeGain=solo.multiplayer.incomeGain,unlockWave=solo.multiplayer.unlockWave,tier=solo.multiplayer.tier,role=solo.multiplayer.role};
                return new MultiplayerMonsterOffer{enabled=id=="orc",price=Rules.summonPrice};
            }
            if(catalog!=null&&catalog.TryGet(id,out var entry))return entry.multiplayer;
            return new MultiplayerMonsterOffer{enabled=id=="orc",price=Rules.summonPrice,incomeGain=1};
        }
        private void Dispatch(BoardSimulation board,bool priority,float multiplier)
        {
            var order=board.TakeSummon();
            if(order.target<0)order.target=Boards.Length==1?board.BoardId:Targets[board.BoardId];
            int steps=0;
            while(order.target>=0&&Boards[order.target].Eliminated&&steps++<Boards.Length)order.target=Targets[order.target];
            if(order.target>=0&&!Boards[order.target].Eliminated&&(Boards[order.target].Lives>0||Boards[order.target].IgnoreZeroLives))
            {
                if(Simulates(order.target))Boards[order.target].Spawn(++minionId,board.BoardId,multiplier,order.monsterId,Clock.Round,priority,true);
                else SummonDispatched?.Invoke(board.BoardId,order.monsterId,Clock.Round,multiplier);
            }
        }
        public void Tick(float dt)
        {
            if(Finished)return;
            // Reapply from authoritative rules, including bots enabled after match startup.
            for(int i=0;i<Boards.Length;i++)Boards[i].IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting&&Bots[i];
            var solo=Boards[0].SoloDraft;
            if(solo)
            {
                if(Boards[0].Choosing)return;
                // Skip preparation, portal transitions and empty gift rounds.
                while(!Clock.Complete&&(Clock.Phase!=RoundPhase.Combat||Rules.waves.useStages&&Clock.Entry.kind==StageRoundKind.Gift))
                    Clock.Advance(Clock.Remaining);
            }
            var previousPhase=Clock.Phase;
            // Attacks run on a fixed schedule. Surviving enemies carry into Preparation and later waves.
            bool giftRound=Rules.waves.useStages&&Clock.Phase==RoundPhase.Combat&&Clock.Entry?.kind==StageRoundKind.Gift;

            Clock.Advance(dt);
            if((previousPhase==RoundPhase.Combat||previousPhase==RoundPhase.PortalRotation)&&Clock.Phase==RoundPhase.Rest)
                foreach(var board in Boards)if(!board.Eliminated)board.FreeRefreshes++;
            bool pauseCombat = giftRound || CombatPaused;
            float multiplier=OrcMultiplier;
            int spawnFrom=plannedSpawn;
            bool plannedCombat=!pauseCombat&&CurrentWave!=null&&(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat);
            if(plannedCombat)
                while(plannedSpawn<CurrentWave.spawns.Length&&CurrentWave.spawns[plannedSpawn].at<combatElapsed+dt+.00001f)plannedSpawn++;
            for(int i=0;i<Boards.Length;i++)
            {
                var board=Boards[i];
                if(!Simulates(i))continue;
                board.TickShop(dt);
                board.CurrentRound=Clock.Round;board.EventTime=Clock.Elapsed;
                if(!board.Eliminated&&agents[i]!=null){board.BotTimer-=dt;if(board.BotTimer<=0){board.BotTimer=Rules.botThinkSeconds;agents[i].Think(this,i);}}
                if(!pauseCombat&&(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat))
                {
                    // Default waves retain their own plan alongside paid summons.
                    if(!board.Eliminated&&CurrentWave!=null){for(int n=spawnFrom;n<plannedSpawn;n++)board.Spawn(++minionId,-1,1f,CurrentWave.spawns[n].monsterId,Clock.Entry?.wave??Clock.Round,healthMultiplier:Clock.Entry?.healthMultiplier??1,visualScale:Clock.Entry?.visualScale??1,bossReward:Rules.waves.useStages&&Clock.Entry?.kind==StageRoundKind.Boss);}
                    else if(!board.Eliminated&&Clock.Phase==RoundPhase.Combat){board.WaveTimer-=dt;while(board.WaveTimer<=0){board.WaveTimer+=Rules.waveInterval/multiplier;board.Spawn(++minionId,-1,multiplier,waveTypes[board.WaveSpawnIndex++%waveTypes.Length],Clock.Round);}}
                    if(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat)
                    {
                        // Live purchases bypass both the saved schedule and the entrance backlog.
                        while(board.HasCombatSummons)Dispatch(board,true,multiplier);
                        board.PlannedSendTimer-=dt;
                        while(board.SavedSummons>0&&board.PlannedSendTimer<=.00001f)
                        {board.PlannedSendTimer+=board.PlannedSendInterval;Dispatch(board,false,multiplier);}

                    }
                }
            }
            if(!pauseCombat)foreach(var board in Boards)if(Simulates(board.BoardId)&&!board.Eliminated)board.Tick(dt);
            if(Rules.waves.useStages&&(Clock.Complete||Boards.All(b=>b.Eliminated||b.Lives<=0&&!b.IgnoreZeroLives)))
            {foreach(var board in Boards)if(board.Lives<=0&&!board.Eliminated&&!board.IgnoreZeroLives)board.Eliminate();Finished=true;Winner=Clock.Complete?Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated&&(Boards[i].Lives>0||Boards[i].IgnoreZeroLives)).OrderByDescending(i=>Boards[i].Lives).ThenByDescending(i=>Boards[i].Gold).ThenBy(i=>i).DefaultIfEmpty(-1).First():-1;}
            if(Boards.Length>1)
            {
                foreach(var board in Boards)if(!board.Eliminated&&board.Lives<=0&&!board.IgnoreZeroLives)board.Eliminate();
                RemoveEliminatedTargets();
                var survivors=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
                if(survivors.Length<=1){Finished=true;Winner=survivors.Length==1?survivors[0]:-1;}
            }
            if(solo&&!Finished&&previousPhase==RoundPhase.Combat&&Clock.Phase==RoundPhase.Rest&&
                (!Rules.waves.useStages||Clock.Round<Rules.waves.TotalRounds))Boards[0].Draft();
            if(!pauseCombat)TransferEscapedUnits();
            if(previousPhase==RoundPhase.Combat&&Clock.Phase==RoundPhase.Rest&&Boards.Length>1&&!Finished&&Boards[0].Definition.Portals.Length==0)RotateTargets();
            if(!pauseCombat&&Clock.Phase==RoundPhase.Combat)combatElapsed+=dt;
            // An affinity unlock can make the first offers available. Roll on
            // the same tick even when presentation skips intermediate frames.
            foreach(var board in Boards)
                if(Simulates(board.BoardId)&&board.MinionOffers.Length==0)RollMinions(board);
        }
        private void TransferEscapedUnits()
        {
            foreach(var source in Boards)
            {
                if(!Finished&&Boards.Length>1)
                {
                    int target=Targets[source.BoardId],steps=0;
                    while(target>=0&&target!=source.BoardId&&Boards[target].Eliminated&&steps++<Boards.Length)target=Targets[target];
                    if(target>=0&&target!=source.BoardId&&!Boards[target].Eliminated)
                        foreach(var unit in source.EscapedUnits)
                        {
                            if(Simulates(target))ReceiveTraveller(target,unit);
                            else UnitEscaped?.Invoke(source.BoardId,unit);
                        }
                }
                source.EscapedUnits.Clear();
            }
        }
        private void RemoveEliminatedTargets()
        {
            bool changed=false;var next=(int[])Targets.Clone();
            for(int i=0;i<Boards.Length;i++)
            {
                int target=Targets[i],steps=0;
                while(target>=0&&Boards[target].Eliminated&&steps++<Boards.Length)target=Targets[target];
                next[i]=Boards[i].Eliminated||target==i||steps>=Boards.Length?-1:target;
                changed|=next[i]!=Targets[i];
            }
            if(changed){Targets=next;UpdatePortalRoutes();}
        }
        public void SynchronizeTargets(int[] targets)
        {
            if(targets==null||targets.Length!=Boards.Length||Targets.SequenceEqual(targets))return;
            Targets=(int[])targets.Clone();UpdatePortalRoutes();
        }
        private float SecondsUntilNextAttack()
        {
            if(Finished)return 0;
            if(!Rules.waves.useStages)return Clock.Phase==RoundPhase.Combat?0:Clock.Remaining+(Clock.Phase==RoundPhase.PortalRotation?0:Rules.rotationSeconds);
            if(Clock.Phase==RoundPhase.Combat&&(Clock.Entry.kind==StageRoundKind.Attack||Clock.Entry.kind==StageRoundKind.Boss))return 0;
            float seconds=Clock.Remaining;
            if(Clock.Phase!=RoundPhase.Build&&Clock.Phase!=RoundPhase.Rest)seconds+=Clock.PreparationAfter(Clock.Round);
            for(int round=Clock.Round+1;round<=Rules.waves.TotalRounds;round++)
            {
                var entry=Rules.waves.RoundAt(round);
                if(entry.kind==StageRoundKind.Attack||entry.kind==StageRoundKind.Boss)return seconds;
                seconds+=entry.seconds+Clock.PreparationAfter(round);
            }
            return 0;
        }
        public PlayerSummary CreatePlayerSummary(int i)
        {
            var b=Boards[i];
            return new PlayerSummary{freeRefreshes=b.FreeRefreshes,minionOffers=(string[])b.MinionOffers.Clone(),minionStock=(int[])b.MinionStock.Clone(),hexPlacements=b.HexPlacements,incomePayments=b.IncomePayments,lastIncomePayment=b.LastIncomePayment,summonPurchases=b.SummonPurchases,lastPurchasedMonster=b.LastPurchasedMonster,id=i,name=Bots[i]?"Bot "+(i+1):"Player "+(i+1),bot=Bots[i],eliminated=b.Eliminated,income=b.Income,gold=b.Gold,lives=b.Lives,target=Targets[i],
                    incomingPortal=b.IncomingPortal,outgoingPortal=b.OutgoingPortal,incoming=Array.IndexOf(Targets,i),queued=b.Queued,towers=b.Towers.Count(t=>t),minions=b.Minions.Count,pendingSpawns=b.PendingSpawns,justicarAffinity=b.JusticarAffinity,unlockedJusticarAffinity=b.UnlockedJusticarAffinity};
        }
        public MatchSummary Summary(string matchId)
        {
            var orcOffer=SummonOffer("orc");
            return new MatchSummary{completedStages=Clock.Complete,finished=Finished,winner=Winner,summonIncomeGain=orcOffer.incomeGain,staged=Rules.waves.useStages,stage=Rules.waves.StageNumber(Math.Max(1,Clock.Round)),stageSlot=Rules.waves.StageSlot(Math.Max(1,Clock.Round)),stageRounds=Rules.waves.useStages&&Clock.Round==0?new[]{StageRoundKind.Gift}:Rules.waves.useStages?Rules.waves.stages[Rules.waves.StageNumber(Math.Max(1,Clock.Round))-1].rounds.Select(r=>r.kind).ToArray():null,roundKind=Clock.Entry?.kind??StageRoundKind.Attack,matchId=matchId,phaseDuration=Clock.Duration,stageName=Rules.waves.useStages?Rules.waves.stages[Rules.waves.StageNumber(Math.Max(1,Clock.Round))-1].name:null,phase=Clock.Phase,round=Clock.Round,remaining=Clock.Remaining,elapsed=Clock.Elapsed,
                secondsUntilSummon=SecondsUntilNextAttack(),
                summonHealthScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionHealthScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                summonSpeedScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionSpeedScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                maxLives=Rules.startingLives,towerPrice=Rules.towerPrice,raisePrice=Rules.raisePrice,refreshPrice=Rules.refreshPrice,summonPrice=orcOffer.price,
                players=Enumerable.Range(0,Boards.Length).Select(CreatePlayerSummary).ToArray()};
        }
    }
}
