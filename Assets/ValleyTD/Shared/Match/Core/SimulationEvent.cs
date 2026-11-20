using System;

namespace ValleyTD.Match
{
    [Serializable] public sealed class SimulationEvent
    {
        public string kind,source,monsterId;
        public int board,round,spawnRound,attacker=-1,amount,count=1,gold,lives,lifeLoss;
        public float time;
    }
}
