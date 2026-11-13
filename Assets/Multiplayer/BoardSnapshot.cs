using System;
using System.Linq;
using UnityEngine;

[Serializable]
public sealed class BoardSnapshot
{
    [Serializable] public sealed class Orc { public int id; public Vector3 p; public float yaw,speed; public int hp,maxHp; public int model; }
    [Serializable] public sealed class Shot { public int id,kind;public Vector3 from,to; }
    [Serializable] public sealed class Beam { public int cell,target;public Vector3 from,to; }
    public string matchId;
    public int board, sequence, lives, riverStyle;
    public int gold;
    public int[] offers;
    public bool[] sold;
    public Shot[] shots;
    public Beam[] beams;
    public float[] heights;
    public bool[] towers;
    public int[] towerKinds;
    public Orc[] orcs;
    public bool IsValid()
    {
        return !string.IsNullOrEmpty(matchId) && matchId.Length<=64 && board>=0 && board<8 && sequence>0 &&
            lives>=0 && lives<=100000 && riverStyle>=0 && riverStyle<=1 &&
            heights!=null && heights.Length>0 && heights.Length<=1024 && towers!=null && towers.Length==heights.Length &&
            towerKinds!=null && towerKinds.Length==heights.Length && towerKinds.All(k=>k>=0&&k<=2) &&
            beams!=null&&beams.Length<=heights.Length&&beams.All(b=>b!=null&&b.cell>=0&&b.cell<heights.Length&&towers[b.cell]&&towerKinds[b.cell]==2&&b.target>0&&Finite(b.from.x)&&Finite(b.from.y)&&Finite(b.from.z)&&Finite(b.to.x)&&Finite(b.to.y)&&Finite(b.to.z))&&
            heights.All(h=>!float.IsNaN(h)&&!float.IsInfinity(h)&&h>=.05f&&h<=1000f) &&
            orcs!=null && orcs.Length<=256 && orcs.All(o=>o!=null && o.hp>0 && o.maxHp>=o.hp && Finite(o.speed)&&o.speed>0 && o.model>=0 && o.model<64 &&
                Finite(o.yaw)&&Finite(o.p.x)&&Finite(o.p.y)&&Finite(o.p.z)&&o.p.sqrMagnitude<100000000f) &&
            orcs.Select(o=>o.id).Distinct().Count()==orcs.Length;
    }
    private static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
}


