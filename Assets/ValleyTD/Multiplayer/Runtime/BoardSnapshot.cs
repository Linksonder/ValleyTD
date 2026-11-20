using System;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;

[Serializable]
public sealed class BoardSnapshot
{
    public const int MaxCreatures=4096;
    public const int MaxShots=128;
    [Serializable] public sealed class Orc { public int id; public Vector3 p; public float yaw,speed; public int hp,maxHp; public string monsterId; }
    [Serializable] public sealed class Shot { public int id,kind,targetId;public Vector3 from,to;public float duration,age; }
    [Serializable] public sealed class Beam { public int cell,target;public Vector3 from,to; }
    public string matchId;
    public int board, sequence, lives, riverStyle;
    public int openingRaisesRemaining;
    public int hexBoxesOpened,pendingHexPiece=-1;
    public bool hexBoxPending;
    public int[] hexBoxChoices;
    public int[] traitShards;
    public float[] towerDamageBonus,towerSpeedBonus;
    public int gold,justicarAffinity,unlockedJusticarAffinity;
    public int[] traitAffinities,unlockedAffinities;
    public int[] towerLevels,towerShards,blessings,offerPrices;
    public bool[] offerUsable;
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
            openingRaisesRemaining>=0&&openingRaisesRemaining<=5&&hexBoxesOpened>=0&&pendingHexPiece>=-1&&pendingHexPiece<HexPieces.VariantCount&&(!hexBoxPending?pendingHexPiece==-1:hexBoxChoices!=null&&hexBoxChoices.Length==3&&hexBoxChoices.All(v=>v>=0&&v<HexPieces.VariantCount)&&(pendingHexPiece<0||hexBoxChoices.Contains(pendingHexPiece)))&&
            traitShards!=null&&traitShards.Length==TowerStats.TraitCount&&traitShards.All(v=>v>=0)&&
            towerDamageBonus!=null&&towerDamageBonus.Length==heights?.Length&&towerDamageBonus.All(v=>Finite(v)&&v>=0)&&
            towerSpeedBonus!=null&&towerSpeedBonus.Length==heights?.Length&&towerSpeedBonus.All(v=>Finite(v)&&v>=0)&&
            lives>=0 && lives<=100000 && riverStyle>=0 && riverStyle<=1 &&
            heights!=null && heights.Length>0 && heights.Length<=1024 && towers!=null && towers.Length==heights.Length &&
            towerKinds!=null && towerKinds.Length==heights.Length && towerKinds.All(k=>k>=0&&k<TowerStats.KindCount) &&
            towerLevels!=null&&towerLevels.Length==heights.Length&&towerLevels.All(v=>v>=1)&&
            towerShards!=null&&towerShards.Length==heights.Length&&towerShards.All(v=>v>=0&&v<=100)&&
            blessings!=null&&blessings.Length==heights.Length&&blessings.All(v=>v>=0)&&
            offers!=null&&offers.Length==TowerStats.OfferCount&&offers.All(o=>o>=0&&o<TowerStats.CardCount)&&
            offerPrices!=null&&offerPrices.Length==TowerStats.OfferCount&&offerPrices.Select((v,i)=>v>=1||(v==0&&openingRaisesRemaining>0&&offers[i]==(int)OfferKind.RaiseHex)).All(v=>v)&&offerUsable!=null&&offerUsable.Length==TowerStats.OfferCount&&
            (traitAffinities==null||(traitAffinities.Length==TowerStats.TraitCount&&traitAffinities.All(v=>v>=0)))&&
            (unlockedAffinities==null||(unlockedAffinities.Length==TowerStats.TraitCount&&unlockedAffinities.All(v=>v>=0)))&&
            justicarAffinity>=0&&unlockedJusticarAffinity>=justicarAffinity&&
            (shots==null||(shots.Length<=MaxShots&&shots.All(s=>s!=null&&s.id>0&&s.kind>=0&&s.kind<TowerStats.KindCount&&
                Finite(s.age)&&s.age>=0f&&Finite(s.duration)&&s.duration>=0f&&
                Finite(s.from.x)&&Finite(s.from.y)&&Finite(s.from.z)&&Finite(s.to.x)&&Finite(s.to.y)&&Finite(s.to.z))))&&
            beams!=null&&beams.Length<=heights.Length&&beams.All(b=>b!=null&&b.cell>=0&&b.cell<heights.Length&&towers[b.cell]&&(towerKinds[b.cell]==(int)TowerKind.Runekeeper||towerKinds[b.cell]==(int)TowerKind.FrostRune||towerKinds[b.cell]==(int)TowerKind.PrismBeam)&&b.target>0&&Finite(b.from.x)&&Finite(b.from.y)&&Finite(b.from.z)&&Finite(b.to.x)&&Finite(b.to.y)&&Finite(b.to.z))&&
            heights.All(h=>!float.IsNaN(h)&&!float.IsInfinity(h)&&h>=.05f&&h<=1000f) &&
            orcs!=null && orcs.Length<=MaxCreatures && orcs.All(o=>o!=null && o.hp>0 && o.maxHp>=o.hp && Finite(o.speed)&&o.speed>0 && !string.IsNullOrEmpty(o.monsterId)&&o.monsterId.Length<=64 &&
                Finite(o.yaw)&&Finite(o.p.x)&&Finite(o.p.y)&&Finite(o.p.z)&&o.p.sqrMagnitude<100000000f) &&
            orcs.Select(o=>o.id).Distinct().Count()==orcs.Length;
    }
    private static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
}


