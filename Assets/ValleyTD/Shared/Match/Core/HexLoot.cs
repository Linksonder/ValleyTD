using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public static class HexPieces
    {
        public const int VariantCount=18;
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
        public int HexBoxesOpened {get;private set;}
        public bool HexBoxPending {get;private set;}
        public int PendingHexPiece {get;private set;}=-1;
        public int[] HexBoxChoices {get;private set;}=Array.Empty<int>();
        public int HexBoxPrice=>HexPieces.Price(HexBoxesOpened);
        public bool OpenHexBox()
        {
            if(Eliminated||HexBoxPending||Gold<HexBoxPrice)return false;
            var choices=Enumerable.Range(0,3).Select(shape=>{
                int start=random.Next(6);
                return Enumerable.Range(0,6).Select(r=>shape*6+(start+r)%6).Where(v=>HasHexPiecePlacement(v)).DefaultIfEmpty(shape*6+start).First();
            }).ToArray();
            if(!choices.Any(HasHexPiecePlacement))return false;
            int price=HexBoxPrice;Gold-=price;HexBoxesOpened++;HexBoxPending=true;PendingHexPiece=-1;HexBoxChoices=choices;
            Emit("purchase","hex-box",-price);return true;
        }
        public bool ChooseHexPiece(int variant)
        {
            if(!HexBoxPending||PendingHexPiece>=0||!HexBoxChoices.Contains(variant)||!HasHexPiecePlacement(variant))return false;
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
            if(cells.Length==0||cells.Any(c=>c<0||Towers[c]||Definition.Cells[c].river||c==Definition.Spawn||c==Definition.Goal||!Mathf.Approximately(Heights[c],1)))return false;
            if(Minions.Any(m=>cells.Any(c=>m.cell==c||m.next==c||TouchesHex(m.position,c,m.groundRadius))))return false;
            foreach(int c in cells)Heights[c]+=1;
            try{var flow=Flow(-1);return flow[Definition.Spawn]>=0&&Minions.All(m=>flow[m.cell]>=0&&(m.next<0||flow[m.next]>=0));}
            finally{foreach(int c in cells)Heights[c]-=1;}
        }
        public bool PlaceHexPiece(int anchor)
        {
            if(!CanPlaceHexPiece(anchor))return false;
            foreach(int c in HexPieceCells(PendingHexPiece,anchor))Heights[c]+=1;
            Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;
            Emit("terrain","hex-piece",0,null,HexPieces.Offsets(PendingHexPiece).Length);
            HexBoxPending=false;PendingHexPiece=-1;HexBoxChoices=Array.Empty<int>();return true;
        }
    }
}
