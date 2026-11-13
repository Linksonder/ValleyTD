using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum RoundPhase { Build, PortalRotation, Combat, Rest }
    public enum CommandKind { Buy, Refresh, Summon, Spectate }
    public enum OfferKind { ArrowTower, RaiseHex, WildfangTower, RunekeeperTower }
    public enum TowerKind { Paladin, Wildfang, Runekeeper }
    public static class TowerStats
    {
        public static int Damage(TowerKind kind)=>kind==TowerKind.Runekeeper?2:kind==TowerKind.Wildfang?10:20;
        public static float Interval(TowerKind kind)=>kind==TowerKind.Runekeeper?.25f:kind==TowerKind.Wildfang?.4f:1f;
        public static float MuzzleHeight(TowerKind kind)=>kind==TowerKind.Wildfang?.893f:kind==TowerKind.Runekeeper?1.1842f:1f;
    }
    [Serializable] public sealed class MatchRules
    {
        public int seed=1347;
        public float buildSeconds=20, rotationSeconds=3, combatSeconds=25, restSeconds=8;
        public float tickSeconds=.1f, waveInterval=1.5f, summonInterval=.75f, botThinkSeconds=1f;
        public float orcGrowthPerRound=.15f;
        public int startingGold=30, startingLives=20, roundIncome=5, towerPrice=10, raisePrice=5, refreshPrice=5, summonPrice=3;
        public MatchRules Copy()=> (MatchRules)MemberwiseClone();
        public void Validate()
        {
            if(float.IsNaN(orcGrowthPerRound)||float.IsInfinity(orcGrowthPerRound)||orcGrowthPerRound<0)throw new ArgumentException("Orc growth must be finite and nonnegative.");
            foreach(float value in new[]{buildSeconds,rotationSeconds,combatSeconds,restSeconds,tickSeconds,waveInterval,summonInterval,botThinkSeconds})
                if(float.IsNaN(value)||float.IsInfinity(value)||value<=0)throw new ArgumentException("Match durations must be finite and positive.");
            if(startingGold<0||startingLives<1||roundIncome<0||towerPrice<1||raisePrice<1||refreshPrice<1||summonPrice<1)throw new ArgumentException("Invalid match economy.");
        }
    }
    [Serializable] public sealed class PlayerCommand { public CommandKind kind; public int offer,x,y,count=1,sequence,view; }
    [Serializable] public sealed class PlayerSummary
    {
        public int id,gold,lives,target,incoming,queued,towers,minions;
        public bool bot;
        public string name;
    }
    [Serializable] public sealed class MatchSummary
    {
        public string matchId;
        public RoundPhase phase;
        public int round,sequence;
        public float remaining,elapsed;
        public int maxLives,towerPrice,raisePrice,refreshPrice,summonPrice;
        public PlayerSummary[] players;
        public bool CanBuild=>phase!=RoundPhase.PortalRotation;
        public bool CanSummon=>phase!=RoundPhase.PortalRotation;
    }
    public sealed class PhaseClock
    {
        private readonly MatchRules rules;
        public RoundPhase Phase { get; private set; }=RoundPhase.Build;
        public int Round { get; private set; }
        public float Remaining { get; private set; }
        public float Elapsed { get; private set; }
        public event Action<RoundPhase> Changed;
        public PhaseClock(MatchRules rules){this.rules=rules;Remaining=rules.buildSeconds;}
        public void Advance(float dt)
        {
            if(dt<0||float.IsNaN(dt)||float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));
            Elapsed+=dt;Remaining-=dt;
            while(Remaining<=0)
            {
                switch(Phase)
                {
                    case RoundPhase.Build: case RoundPhase.Rest: Phase=RoundPhase.PortalRotation;Round++;Remaining+=rules.rotationSeconds;break;
                    case RoundPhase.PortalRotation: Phase=RoundPhase.Combat;Remaining+=rules.combatSeconds;break;
                    default: Phase=RoundPhase.Rest;Remaining+=rules.restSeconds;break;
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
    public sealed class BoardDefinition
    {
        public sealed class Cell { public int x,y;public Vector3 position;public float height;public bool river,crossing,tower;public TowerKind towerKind; }
        public readonly Cell[] Cells;
        public readonly int[][] Neighbours;
        public readonly int Spawn,Goal;
        private readonly Dictionary<Vector2Int,int> indices;
        private static readonly Vector2Int[] Even={new Vector2Int(0,1),new Vector2Int(1,0),new Vector2Int(1,-1),new Vector2Int(0,-1),new Vector2Int(-1,-1),new Vector2Int(-1,0)};
        private static readonly Vector2Int[] Odd={new Vector2Int(0,1),new Vector2Int(1,1),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(-1,0),new Vector2Int(-1,1)};
        public BoardDefinition(Cell[] cells,Vector2Int spawn,Vector2Int goal)
        {
            Cells=cells;indices=new Dictionary<Vector2Int,int>();for(int i=0;i<cells.Length;i++)indices.Add(new Vector2Int(cells[i].x,cells[i].y),i);
            Spawn=Index(spawn.x,spawn.y);Goal=Index(goal.x,goal.y);if(Spawn<0||Goal<0||Spawn==Goal)throw new ArgumentException("Invalid board endpoints.");
            Neighbours=new int[cells.Length][];
            for(int i=0;i<cells.Length;i++){var p=new Vector2Int(cells[i].x,cells[i].y);Neighbours[i]=((p.x&1)==0?Even:Odd).Select(d=>indices.TryGetValue(p+d,out int id)?id:-1).Where(id=>id>=0).ToArray();}
        }
        public int Index(int x,int y)=>indices.TryGetValue(new Vector2Int(x,y),out int index)?index:-1;
        public Vector3 Ground(int cell)=>Cells[cell].position+Vector3.up;
    }
}



