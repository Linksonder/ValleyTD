using UnityEngine;

namespace ValleyTD.Match
{
    /// <summary>Six fixed seats surrounding a vacant central hex.</summary>
    public static class PortalRingLayout
    {
        public const float Spacing=28f;
        public static Vector3 Offset(int slot)
        {
            float angle=slot*Mathf.PI/3;
            return new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*Spacing;
        }
        public static int Incoming(int slot)=>(slot+4)%6;
        public static int Outgoing(int slot)=>(slot+2)%6;
        public static int SlotFromOutgoing(int portal)=>(portal+4)%6;
        public static int SlotForPlayer(int player,int[] targets,int round)
        {
            int first=System.Array.FindIndex(targets,t=>t>=0);
            if(first<0)return (player+round)%6;
            int current=first;
            for(int rank=0;rank<targets.Length;rank++)
            {
                if(current==player)return (rank+round)%6;
                current=targets[current];if(current<0||current==first)break;
            }
            return (player+round)%6;
        }
    }
}
