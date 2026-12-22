using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum RoundPhase { Build, PortalRotation, Combat, Rest }
    public enum CommandKind { Buy, Refresh, Summon, Spectate, Upgrade, OpenHexBox, ChooseHexPiece, PlaceHexPiece, ClaimGift, StoreHexPiece, EquipHexPiece, ReturnHexPiece, OpenGift, BuyNormalHex, PlaceInventoryItem, ChooseGiftPiece, BuyPlaceNormalHex, DestroyHex, BeginShardUpgrade, ChooseShardUpgrade, MovePlacedObject, DestroyTower, SetShopPlacement, RefreshMinions }
    public enum OfferKind { ArrowTower, RaiseHex, WildfangTower, RunekeeperTower, CannonTower, BallistaTower, JusticarWatchtower, SunArbalestUpgrade, VotiveChapelUpgrade, DawnMortar, Judgment, HighJusticar, SolarBastion, ThornPiercer, Snarefang, BriarVolley, Huntmaster, Elderfang, Worldthorn, ArcaneBurst, FrostRune, StormGlyph, ArcaneLance, PrismBeam, Cataclysm, SporebornTower, SunspireBeacon, SanctuaryOfGrace, FangBallista, FalconRoost, SpiralTotem, SporeMortar, JusticarShard, WildfangShard, RunekeeperShard, SporebornShard, HexBox, ScraplingBoltwatch, ScraplingsShard, ScraplingBoomcannon, ScraplingSawspitter, RuneWeaver=86 }
    public enum TowerKind { Paladin, Wildfang, Runekeeper, Cannon, Ballista, JusticarWatchtower, SunArbalest, VotiveChapel, DawnMortar, Judgment, HighJusticar, SolarBastion, ThornPiercer, Snarefang, BriarVolley, Huntmaster, Elderfang, Worldthorn, ArcaneBurst, FrostRune, StormGlyph, ArcaneLance, PrismBeam, Cataclysm, Sporeborn, SunspireBeacon, SanctuaryOfGrace, FangBallista, FalconRoost, SpiralTotem, SporeMortar, ScraplingBoltwatch, ScraplingBoomcannon, ScraplingSawspitter, RuneWeaver }
    public static class TowerStats
    {
        public const int OfferCount=5, KindCount=35, CardCount=94, TraitCount=5;
        public const float SplashRadius=1.15f, PierceHalfWidth=.22f;
        public static TowerAttack ProjectileAttack(TowerKind kind, TowerFormDefinition form)
        {
            if (form == null && kind == TowerKind.SporeMortar) return TowerAttack.Splash;
            if (kind == TowerKind.Cannon) return TowerAttack.Splash;
            if (kind == TowerKind.Ballista) return TowerAttack.Pierce;
            return form?.attack ?? TowerAttack.Arrow;
        }

        public static bool TracksProjectileTarget(TowerKind kind, TowerAttack attack, TowerFormDefinition form=null) =>
            attack == TowerAttack.Arrow || (form?.UsesCharge ?? (kind == TowerKind.ArcaneBurst || kind == TowerKind.Sporeborn));

        public static float ProjectileFlightTime(TowerKind kind, TowerAttack attack, Vector3 from, Vector3 to)
        {
            float speed = attack == TowerAttack.Pierce ? 14f :
                attack == TowerAttack.Splash ? (kind == TowerKind.SporeMortar ? 8.5f : 10f) : 22f;
            return Mathf.Max(.12f, Vector3.Distance(from, to) / speed);
        }
        public static int Damage(TowerKind kind)=>kind==TowerKind.FangBallista?28:kind==TowerKind.FalconRoost?14:kind==TowerKind.Cannon?24:kind==TowerKind.Ballista?32:kind==TowerKind.Runekeeper?2:kind==TowerKind.Wildfang?10:20;
        public static float Interval(TowerKind kind)=>kind==TowerKind.FangBallista?1.5f:kind==TowerKind.FalconRoost?.65f:kind==TowerKind.Cannon?2.5f:kind==TowerKind.Ballista?2f:kind==TowerKind.Runekeeper?.25f:kind==TowerKind.Wildfang?.4f:1f;
        public static int Range(TowerKind kind)=>kind==TowerKind.ScraplingBoomcannon?3:2;
        public static float MuzzleHeight(TowerKind kind)=>kind==TowerKind.ScraplingBoomcannon?.7319f:kind==TowerKind.ScraplingSawspitter?.546f:kind==TowerKind.ScraplingBoltwatch?1.12775f:kind==TowerKind.FangBallista?1.21f:kind==TowerKind.FalconRoost?1.53f:kind==TowerKind.SporeMortar?1.4f:kind==TowerKind.SpiralTotem?1.85f:kind==TowerKind.Sporeborn?1.05f:kind==TowerKind.Cannon?1.12f:kind==TowerKind.Ballista?1.2f:kind==TowerKind.Wildfang?.893f:kind==TowerKind.Runekeeper?1.1842f:1f;
        public static TowerKind FromOffer(OfferKind offer)=>offer==OfferKind.ScraplingBoomcannon?TowerKind.ScraplingBoomcannon:offer==OfferKind.ScraplingSawspitter?TowerKind.ScraplingSawspitter:offer==OfferKind.ScraplingBoltwatch?TowerKind.ScraplingBoltwatch:offer==OfferKind.FangBallista?TowerKind.FangBallista:offer==OfferKind.FalconRoost?TowerKind.FalconRoost:offer==OfferKind.CannonTower?TowerKind.Cannon:offer==OfferKind.BallistaTower?TowerKind.Ballista:offer==OfferKind.WildfangTower?TowerKind.Wildfang:offer==OfferKind.RunekeeperTower?TowerKind.Runekeeper:TowerKind.Paladin;
    }
    [Serializable] public sealed class MatchRules
    {
        public int seed=1347;
        public MazeSettings maze=new MazeSettings();
        [Tooltip("Testing only: bots keep playing at zero lives.")] public bool keepBotsAliveForTesting;
        [Tooltip("Testing only: all players keep playing at zero lives.")] public bool keepPlayersAliveForTesting;
        public int openingFreeRaises=0;
        public const int DefaultStartingGold=60;
        public const float DefaultBuildSeconds=60;
        [Min(0)] public int earlyPreparationRounds=3;
        [Min(1)] public float earlyPreparationSeconds=45;
        public float buildSeconds=DefaultBuildSeconds, rotationSeconds=3, combatSeconds=25, restSeconds=30;
        public float tickSeconds=.1f, waveInterval=1.5f, summonInterval=.75f, botThinkSeconds=1f;
        public float orcGrowthPerRound=.15f;
        public int startingGold=DefaultStartingGold, startingLives=20, roundIncome=5, towerPrice=10, raisePrice=5, refreshPrice=5, summonPrice=3;
        [HideInInspector] public WaveSettings waves=new WaveSettings();
        [HideInInspector] public TowerProgressionSettings towerProgression=new TowerProgressionSettings();
        // Unity can retain the old nested serialized object across script reloads.
        public void UpgradeLegacyOpening()
        {
            if(startingGold==30&&buildSeconds==20){startingGold=DefaultStartingGold;buildSeconds=DefaultBuildSeconds;}
            if(startingGold==60&&buildSeconds==45)buildSeconds=DefaultBuildSeconds;
            if(restSeconds==8)restSeconds=30;
        }
        public MatchRules Copy(){var copy=(MatchRules)MemberwiseClone();copy.maze=maze?.Copy();copy.waves=waves?.Copy();copy.towerProgression=towerProgression?.Copy();return copy;}
        public void Validate()
        {
            if(maze==null)throw new ArgumentException("Maze settings missing.");maze.Validate();
            if(towerProgression==null)throw new ArgumentException("Tower progression is required.");towerProgression.Validate();
            if(waves==null)throw new ArgumentException("Wave settings are required.");waves.Validate();
            if(float.IsNaN(orcGrowthPerRound)||float.IsInfinity(orcGrowthPerRound)||orcGrowthPerRound<0)throw new ArgumentException("Orc growth must be finite and nonnegative.");
            if(earlyPreparationRounds<0)throw new ArgumentException("Early preparation rounds must be nonnegative.");
            foreach(float value in new[]{buildSeconds,earlyPreparationSeconds,rotationSeconds,combatSeconds,restSeconds,tickSeconds,waveInterval,summonInterval,botThinkSeconds})
                if(float.IsNaN(value)||float.IsInfinity(value)||value<=0)throw new ArgumentException("Match durations must be finite and positive.");
            if(openingFreeRaises<0||openingFreeRaises>5)throw new ArgumentException("Opening free raises must be between zero and five.");
            if(startingGold<0||startingLives<1||roundIncome<0||towerPrice<1||raisePrice<1||refreshPrice<1||summonPrice<1)throw new ArgumentException("Invalid match economy.");
        }
    }
    [Serializable] public sealed class PlayerCommand { public CommandKind kind; public string monsterId; public int[] views; public int offer,x,y,count=1,sequence,view; }
    [Serializable] public sealed class PlayerSummary
    {
        public int incomingPortal=-1,outgoingPortal=-1;
        public int id,gold,lives,target,incoming,queued,towers,minions,pendingSpawns,justicarAffinity,unlockedJusticarAffinity;
        public bool bot,eliminated;
        public int income,summonPurchases,incomePayments,lastIncomePayment;
        public int freeRefreshes;
        public string[] minionOffers;
        public int[] minionStock;
        public int hexPlacements;
        public string lastPurchasedMonster;
        public string name;
    }
    [Serializable] public sealed class MatchSummary
    {
        public bool finished;
        public int winner=-1,summonIncomeGain;
        public string matchId;
        public RoundPhase phase;
        public int round,sequence,simulationTick;
        public double introStartsAt;
        public bool simulationStarted;
        public bool staged,completedStages;
        public int stage,stageSlot;
        public StageRoundKind roundKind;
        public StageRoundKind[] stageRounds;
        public float remaining,elapsed,secondsUntilSummon;
        public int simulationSpeed=1;
        public float phaseDuration=1;
        public string stageName;
        public float summonHealthScale=1,summonSpeedScale=1;
        public int maxLives,towerPrice,raisePrice,refreshPrice,summonPrice;
        public PlayerSummary[] players;
        public MatchSummary WithPlayer(PlayerSummary player)
        {
            var copy=(MatchSummary)MemberwiseClone();copy.players=(PlayerSummary[])players.Clone();copy.players[player.id]=player;return copy;
        }
        public bool IsValid(int count)
        {
            if((simulationSpeed!=1&&simulationSpeed!=2&&simulationSpeed!=4&&simulationSpeed!=8)||float.IsNaN(summonHealthScale)||float.IsInfinity(summonHealthScale)||summonHealthScale<=0||float.IsNaN(summonSpeedScale)||float.IsInfinity(summonSpeedScale)||summonSpeedScale<=0||players==null||players.Length!=count||count<1||count>8||maxLives<1||summonPrice<1||summonIncomeGain<0||
                float.IsNaN(phaseDuration)||float.IsInfinity(phaseDuration)||phaseDuration<=0||float.IsNaN(secondsUntilSummon)||float.IsInfinity(secondsUntilSummon)||secondsUntilSummon<0||
                !Enum.IsDefined(typeof(RoundPhase),phase)||float.IsNaN(remaining)||float.IsInfinity(remaining)||
                float.IsNaN(elapsed)||float.IsInfinity(elapsed)||players.Any(p=>p==null)||
                !players.Select(p=>p.id).SequenceEqual(Enumerable.Range(0,count))||
                players.Any(p=>p.minionOffers==null||p.minionStock==null||p.minionOffers.Length>5||p.minionStock.Length!=p.minionOffers.Length||p.minionOffers.Any(id=>string.IsNullOrEmpty(id)||id.Length>64)||p.minionStock.Any(n=>n<0||n>5)||p.hexPlacements<0||p.incomePayments<0||p.lastIncomePayment<0||p.summonPurchases<0||p.lastPurchasedMonster!=null&&p.lastPurchasedMonster.Length>64||p.lives<0||p.gold<0||p.income<0||p.queued<0||p.target< -1||p.target>=count||p.target==p.id||p.eliminated&&p.lives!=0))return false;
            if(finished)
            {
                var survivors=players.Where(p=>!p.eliminated).ToArray();
                int expected=completedStages&&staged?survivors.OrderByDescending(p=>p.lives).ThenByDescending(p=>p.gold).ThenBy(p=>p.id).Select(p=>p.id).DefaultIfEmpty(-1).First():survivors.Length==1?survivors[0].id:-1;
                if((count<2&&!staged)||(!completedStages&&survivors.Length>1)||winner!=expected)return false;
            }
            else if(winner!=-1)return false;
            var linked=players.Where(p=>p.target>=0).ToArray();
            if(linked.Length==0)return count==1||finished;
            var seen=new HashSet<int>();int current=linked[0].id;
            for(int n=0;n<linked.Length;n++)
            {
                if(current<0||current>=count||!seen.Add(current))return false;
                current=players[current].target;
            }
            return current==linked[0].id&&seen.Count==linked.Length;
        }
        public bool CanBuild=>!finished;
        public bool CanSummon=>!finished&&players!=null&&players.Length>0;
    }
    public sealed class PhaseClock
    {
        private readonly MatchRules rules;
        public RoundPhase Phase { get; private set; }=RoundPhase.Build;
        public int Round { get; private set; }
        public float Remaining { get; private set; }
        public float Elapsed { get; private set; }
        public float PreparationAfter(int round)=>round<rules.earlyPreparationRounds?Math.Max(rules.earlyPreparationSeconds,rules.waves.useStages?(round==0?openingGift:rules.waves.RoundAt(round)).buildSeconds:rules.restSeconds):rules.waves.useStages?rules.waves.RoundAt(round).buildSeconds:rules.restSeconds;
        private float PreparationDuration=>PreparationAfter(Round);
        public float Duration=>rules.waves.useStages?(Phase==RoundPhase.Build?rules.buildSeconds:Phase==RoundPhase.Rest?PreparationDuration:Entry.seconds):Phase==RoundPhase.Build?rules.buildSeconds:Phase==RoundPhase.Rest?PreparationDuration:Phase==RoundPhase.Combat?rules.combatSeconds:rules.rotationSeconds;
        public bool Complete {get;private set;}
        private static readonly StageRound openingGift=new StageRound{kind=StageRoundKind.Gift,seconds=12,buildSeconds=8};
        public StageRound Entry=>rules.waves.useStages&&Round==0?openingGift:rules.waves.RoundAt(Round);
        public event Action<RoundPhase> Changed;
        public PhaseClock(MatchRules rules,int startRound=1){if(startRound<1||startRound>1000)throw new ArgumentOutOfRangeException(nameof(startRound));this.rules=rules;Round=startRound-1;Remaining=rules.buildSeconds;if(rules.waves.useStages&&startRound==1){Phase=RoundPhase.Combat;Remaining=openingGift.seconds;}}
        public void Advance(float dt,bool holdCombat=false,bool finishCombat=false)
        {
            if(dt<0||float.IsNaN(dt)||float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));
            if(Complete)return;
            Elapsed+=dt;
            if(finishCombat&&Phase==RoundPhase.Combat)Remaining=0;
            if(holdCombat&&Phase==RoundPhase.Combat&&Remaining<=dt){Remaining=0;return;}
            Remaining-=dt;
            while(Remaining<=0)
            {
                if(rules.waves.useStages)
                {
                    if(Phase==RoundPhase.Build||Phase==RoundPhase.Rest)
                    {
                        if(Round>=rules.waves.TotalRounds){Complete=true;Remaining=0;return;}
                        Round++;Phase=Entry.kind==StageRoundKind.Portal?RoundPhase.PortalRotation:RoundPhase.Combat;
                        Remaining+=Entry.seconds;
                    }
                    else {Phase=RoundPhase.Rest;Remaining+=PreparationDuration;}
                    Changed?.Invoke(Phase);continue;
                }
                switch(Phase)
                {
                    case RoundPhase.Build: case RoundPhase.Rest: Phase=RoundPhase.PortalRotation;Round++;Remaining+=rules.rotationSeconds;break;
                    case RoundPhase.PortalRotation: Phase=RoundPhase.Combat;Remaining+=rules.combatSeconds;break;
                    default: Phase=RoundPhase.Rest;Remaining+=PreparationDuration;break;
                }
                Changed?.Invoke(Phase);
            }
        }
    }
    public sealed class PortalRingPlanner
    {
        private readonly System.Random random;
        private readonly Dictionary<long,int> encounters=new Dictionary<long,int>();
        private int[] previous;
        public PortalRingPlanner(int seed){random=new System.Random(seed);}
        public int[] Next(int count)
        {
            if(count<2||count>8)throw new ArgumentOutOfRangeException(nameof(count));
            int[] best=null;int bestScore=int.MaxValue;
            for(int attempt=0;attempt<128;attempt++)
            {
                int[] order=Enumerable.Range(0,count).ToArray();
                for(int i=count-1;i>0;i--){int j=random.Next(i+1);int t=order[i];order[i]=order[j];order[j]=t;}
                int[] links=new int[count];for(int i=0;i<count;i++)links[order[i]]=order[(i+1)%count];
                int score=0;
                for(int i=0;i<count;i++){long key=i*8+links[i];if(encounters.TryGetValue(key,out int n))score+=n*10;if(previous!=null&&previous.Length==count&&previous[i]==links[i])score+=1000;}
                if(score<bestScore){best=links;bestScore=score;}
            }
            for(int i=0;i<count;i++){long key=i*8+best[i];encounters.TryGetValue(key,out int n);encounters[key]=n+1;}
            previous=best;return (int[])best.Clone();
        }
        public static bool IsSingleRing(int[] links)
        {
            if(links==null||links.Length<2||links.Length>8)return false;
            var seen=new HashSet<int>();int current=0;
            for(int i=0;i<links.Length;i++){if(current<0||current>=links.Length||!seen.Add(current)||links[current]==current)return false;current=links[current];}
            return current==0&&seen.Count==links.Length;
        }
    }
    /// <summary>Flat-top, odd-column hex range. Heights do not affect firing coverage.</summary>
    public static class HexRange
    {
        public static int Distance(Vector2Int a,Vector2Int b)
        {
            int ar=a.y-(a.x-(a.x&1))/2,br=b.y-(b.x-(b.x&1))/2;
            int q=a.x-b.x,r=ar-br;
            return Math.Max(Math.Abs(q),Math.Max(Math.Abs(r),Math.Abs(q+r)));
        }
        public static int Distance(Vector3 origin,Vector3 point)
        {
            var delta=point-origin;
            float q=delta.x*2f/3f,r=-delta.x/3f+delta.z/Mathf.Sqrt(3f),s=-q-r;
            int qi=Mathf.RoundToInt(q),ri=Mathf.RoundToInt(r),si=Mathf.RoundToInt(s);
            float dq=Mathf.Abs(qi-q),dr=Mathf.Abs(ri-r),ds=Mathf.Abs(si-s);
            if(dq>dr&&dq>ds)qi=-ri-si;else if(dr>ds)ri=-qi-si;else si=-qi-ri;
            return Math.Max(Math.Abs(qi),Math.Max(Math.Abs(ri),Math.Abs(si)));
        }
        public static bool Contains(int distance,int maximum,int blockedInnerRings=0)
            =>maximum>0&&distance<=maximum&&(blockedInnerRings==0||distance>blockedInnerRings);
        public static bool Contains(Vector3 origin,Vector3 point,int maximum,int blockedInnerRings=0)
            =>Contains(Distance(origin,point),maximum,blockedInnerRings);
        public static int Empowered(int rings,float bonus)=>rings+Mathf.RoundToInt(bonus);
        // Conservative world-space reach for spatial queries and piercing flight; hits use hex coverage.
        public static float WorldReach(int rings)=>rings*Mathf.Sqrt(3f)+1f;
    }

    public sealed class BoardDefinition
    {
        public sealed class Cell { public int x,y;public Vector3 position;public float height;public bool river,crossing,tower;public TowerKind towerKind; }
        public readonly Cell[] Cells;
        public readonly int[][] Neighbours;
        public readonly int Spawn,Goal;
        public readonly int[] Portals;
        public readonly bool FixedPortalRoute;
        private readonly Dictionary<Vector2Int,int> indices;
        private static readonly Vector2Int[] Even={new Vector2Int(0,1),new Vector2Int(1,0),new Vector2Int(1,-1),new Vector2Int(0,-1),new Vector2Int(-1,-1),new Vector2Int(-1,0)};
        private static readonly Vector2Int[] Odd={new Vector2Int(0,1),new Vector2Int(1,1),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(-1,0),new Vector2Int(-1,1)};
        public static bool AreNeighbours(Vector2Int source,Vector2Int target)
        {
            foreach(var offset in (source.x&1)==0?Even:Odd)if(source+offset==target)return true;
            return false;
        }
        public BoardDefinition(Cell[] cells,Vector2Int spawn,Vector2Int goal,Vector2Int[] portals=null,bool fixedPortalRoute=false)
        {
            Cells=cells;indices=new Dictionary<Vector2Int,int>();for(int i=0;i<cells.Length;i++)indices.Add(new Vector2Int(cells[i].x,cells[i].y),i);
            Spawn=Index(spawn.x,spawn.y);Goal=Index(goal.x,goal.y);if(Spawn<0||Goal<0||Spawn==Goal)throw new ArgumentException("Invalid board endpoints.");
            FixedPortalRoute=fixedPortalRoute;
            Portals=portals==null?Array.Empty<int>():portals.Select(p=>Index(p.x,p.y)).ToArray();
            if(Portals.Length!=0&&(Portals.Length!=6||Portals.Any(i=>i<0)||Portals.Distinct().Count()!=6))throw new ArgumentException("Six distinct portal cells are required.");
            Neighbours=new int[cells.Length][];
            for(int i=0;i<cells.Length;i++){var p=new Vector2Int(cells[i].x,cells[i].y);Neighbours[i]=((p.x&1)==0?Even:Odd).Select(d=>indices.TryGetValue(p+d,out int id)?id:-1).Where(id=>id>=0).ToArray();}
        }
        public int Index(int x,int y)=>indices.TryGetValue(new Vector2Int(x,y),out int index)?index:-1;
        public Vector3 Ground(int cell)=>Cells[cell].position+Vector3.up;
    }
}



