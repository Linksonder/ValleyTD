using System;
using UnityEngine;
using UnityEngine.EventSystems;
using ValleyTD.Match;

/// <summary>Shared vocabulary and detail content for cards, tree nodes and placed towers.</summary>
public static class TowerPresentation
{
    public static readonly Color JusticarColour=new Color(1f,.78f,.22f);
    private static readonly TowerFormDefinition[] roster=TowerProgressionSettings.Defaults();
    private static readonly Sprite[] icons=new Sprite[TowerStats.CardCount];
    private static Texture2D wildfangSheet;
    private static readonly Sprite[] wildfangArt=new Sprite[4];
    private static Texture2D justicarSheet;
    private static readonly Sprite[] justicarArt=new Sprite[4];
    private static Texture2D sporebornSheet;
    private static readonly Sprite[] sporebornArt=new Sprite[4];
    public static Sprite TraitIcon(int trait)=>trait==4?Resources.Load<Sprite>("UI/Scraplings/SL_Shared_Gear"):trait==0?Resources.Load<Sprite>("UI/Justicar/JC_Shared_Star"):trait==1?Resources.Load<Sprite>("UI/Wildfang/WF_Shared_Paw"):trait==3?Resources.Load<Sprite>("UI/Sporeborn/SB_Shared_Mushroom"):null;
    private static Sprite WildfangArt(int quadrant)
    {
        if(wildfangArt[quadrant]!=null)return wildfangArt[quadrant];
        if(wildfangSheet==null)wildfangSheet=Resources.Load<Texture2D>("UI/Wildfang/WF_Shared_TowerSheet");
        if(wildfangSheet==null)return null;
        float width=wildfangSheet.width*.5f,height=wildfangSheet.height*.5f;
        // Source sheet: banner / Lookout on top; Ballista / Roost below.
        var rect=new Rect(quadrant%2*width,quadrant<2?height:0,width,height);
        var sprite=Sprite.Create(wildfangSheet,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        sprite.name=new[]{"Wildfang Banner","Wildfang Lookout","Fang Ballista","Falcon Roost"}[quadrant];
        wildfangArt[quadrant]=sprite;return sprite;
    }
    private static Sprite JusticarArt(int quadrant)
    {
        if(justicarArt[quadrant]!=null)return justicarArt[quadrant];
        if(justicarSheet==null)justicarSheet=Resources.Load<Texture2D>("UI/Justicar/JC_Shared_TowerSheet");
        if(justicarSheet==null)return null;
        float width=justicarSheet.width*.5f,height=justicarSheet.height*.5f;
        // Source sheet: banner / Watchtower on top; Beacon / Sanctuary below.
        var rect=new Rect(quadrant%2*width,quadrant<2?height:0,width,height);
        var sprite=Sprite.Create(justicarSheet,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        sprite.name=new[]{"Justicar Banner","Justicar Watchtower","Sunspire Beacon","Sanctuary of Grace"}[quadrant];
        justicarArt[quadrant]=sprite;return sprite;
    }
    private static Sprite SporebornArt(int quadrant)
    {
        if(sporebornArt[quadrant]!=null)return sporebornArt[quadrant];
        if(sporebornSheet==null)sporebornSheet=Resources.Load<Texture2D>("UI/Sporeborn/SB_Shared_TowerSheet");
        if(sporebornSheet==null)return null;
        float width=sporebornSheet.width*.5f,height=sporebornSheet.height*.5f;
        // Source sheet: banner / Sporeborn on top; Mortar / Totem below.
        var rect=new Rect(quadrant%2*width,quadrant<2?height:0,width,height);
        var sprite=Sprite.Create(sporebornSheet,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        sprite.name=new[]{"Sporeborn Banner","Sporeborn","Spore Mortar","Spiral Totem"}[quadrant];
        sporebornArt[quadrant]=sprite;return sprite;
    }
    public static int Tier(TowerKind kind)=>Array.Find(roster,f=>f.kind==kind)?.tier??1;
    public static int Trait(TowerKind kind)=>Array.Find(roster,f=>f.kind==kind)?.trait??(kind==TowerKind.Paladin?0:5);
    public static string TraitName(int trait)=>new[]{"JUSTICARS","WILDFANG","RUNEKEEPERS","SPOREBORN","SCRAPLINGS","SIEGE"}[trait];
    public static Color TraitColour(int trait)=>trait==0?JusticarColour:trait==1?new Color(.95f,.28f,.25f):trait==2?new Color(.25f,.65f,1):trait==3?new Color(.75f,.35f,.95f):trait==4?new Color(1f,.47f,.08f):new Color(.8f,.62f,.45f);
    public static string Name(TowerKind kind,TowerProgressionSettings settings)=>settings.Find(kind)?.name??(kind==TowerKind.Paladin?"Paladin":kind==TowerKind.Wildfang?"Wildfang":kind==TowerKind.Runekeeper?"Runekeeper":kind.ToString());
    public static TowerKind Kind(OfferKind offer,TowerProgressionSettings settings)=>settings.Card(offer)?.kind??TowerStats.FromOffer(offer);
    public static string IconResource(OfferKind offer) => offer switch
    {
        OfferKind.ArrowTower => "UI/Towers/JC_T1_Watchtower_Icon",
        OfferKind.JusticarWatchtower => "UI/Towers/JC_T1_Watchtower_Icon_Alternate",
        OfferKind.WildfangTower => "UI/Towers/WF_T1_Lookout_Icon",
        OfferKind.RunekeeperTower => "UI/Towers/RK_T1_Runekeeper_Icon",
        OfferKind.SporebornTower => "UI/Towers/SB_T1_MushroomTower_Icon",
        OfferKind.ScraplingBoltwatch => "UI/Towers/SL_T1_Boltwatch_Icon",
        OfferKind.ScraplingBoomcannon => "UI/Towers/SL_T2_Boomcannon_Icon",
        OfferKind.ScraplingSawspitter => "UI/Towers/SL_T3_Sawspitter_Icon",
        OfferKind.SunArbalestUpgrade => "UI/Towers/JC_T5_SunArbalest_Icon",
        OfferKind.VotiveChapelUpgrade => "UI/Towers/JC_T6_VotiveChapel_Icon",
        _ => "UI/Towers/" + offer
    };
    public static Sprite Icon(OfferKind offer)
    {
        if(offer==OfferKind.ScraplingBoltwatch||offer==OfferKind.ScraplingBoomcannon||offer==OfferKind.ScraplingSawspitter)return Resources.Load<Sprite>(IconResource(offer));
        int sporebornQuadrant=offer==OfferKind.SporebornTower?1:offer==OfferKind.SporeMortar?2:offer==OfferKind.SpiralTotem?3:-1;
        if(sporebornQuadrant>=0){var custom=SporebornArt(sporebornQuadrant);if(custom!=null)return custom;}
        int justicarQuadrant=offer==OfferKind.JusticarWatchtower||offer==OfferKind.ArrowTower?1:offer==OfferKind.SunspireBeacon?2:offer==OfferKind.SanctuaryOfGrace?3:-1;
        if(justicarQuadrant>=0){var custom=JusticarArt(justicarQuadrant);if(custom!=null)return custom;}
        int quadrant=offer==OfferKind.WildfangTower?1:offer==OfferKind.FangBallista?2:offer==OfferKind.FalconRoost?3:-1;
        if(quadrant>=0){var custom=WildfangArt(quadrant);if(custom!=null)return custom;}
        int i=(int)offer;if(icons[i]==null){var form=Array.Find(roster,f=>f.card==offer);var art=form==null?offer:form.trait==0?OfferKind.ArrowTower:form.trait==1?OfferKind.WildfangTower:form.trait==3?OfferKind.SporebornTower:OfferKind.RunekeeperTower;icons[i]=Resources.Load<Sprite>(IconResource(art));}return icons[i];
    }
    public static OfferKind Card(TowerKind kind,TowerProgressionSettings settings)=>settings.Find(kind)?.card??(kind==TowerKind.Wildfang?OfferKind.WildfangTower:kind==TowerKind.Runekeeper?OfferKind.RunekeeperTower:kind==TowerKind.Cannon?OfferKind.CannonTower:kind==TowerKind.Ballista?OfferKind.BallistaTower:OfferKind.ArrowTower);
    public static string Details(TowerKind kind,TowerProgressionSettings settings,int level=1,int shards=0,int blessing=0,int price=-1,float damageBonus=0,float speedBonus=0,float rangeBonus=0)
    {
        var form=settings.Find(kind);bool justicar=form!=null;
        float multiplier=1+damageBonus;
        string heading=$"{Name(kind,settings)}\n{TraitName(Trait(kind))}";
        if(price>=0)heading+=$"  ·  {price} gold";
        int damage=Mathf.RoundToInt((form?.damage??TowerStats.Damage(kind))*multiplier);
        float interval=(form?.interval??TowerStats.Interval(kind))/(1+speedBonus),range=HexRange.Empowered(form?.range??TowerStats.Range(kind),rangeBonus);
        string rangeText=form!=null&&form.minimumRange>0?$"{form.minimumRange:0.##}–{range:0.##} (inner dead zone)":$"{range:0.##}";
        string effect=kind==TowerKind.SunspireBeacon?$"Illuminates one hex within {range:0} hex rings, checking enemy counts every {interval:0.##}s.\nMaintains the busiest eligible hex; ties keep the current target.\nDeals {damage} base light damage each second. Enemies inside take +40% damage from towers. Illumination does not stack.":kind==TowerKind.SanctuaryOfGrace?"Holy aura: +20% damage and +20% attack speed to every attacking tower on the six touching hexes.\nWorks across all factions and hex heights. Multiple Sanctuaries do not stack. This tower does not attack.":form?.attack==TowerAttack.Support?$"Bless one nearby attacker every {interval:0.##}s.\n+{Mathf.RoundToInt(form.blessingDamage*multiplier)} damage on its next attack; range {form.blessingRange:0.##}.\nBlessings do not stack. This tower does not attack.":
            $"{damage} damage every {interval:0.##}s  ·  Range {rangeText}\n"+(form?.attack==TowerAttack.Splash?$"Area blast: radius {form.splashRadius:0.##}.":form?.attack==TowerAttack.Pierce||kind==TowerKind.Ballista?"Pierces every creature along the shot's line.":form?.attack==TowerAttack.Beam?"Rapid single-target magic beam.":kind==TowerKind.Wildfang?"Fast single-target nature shots.":kind==TowerKind.SunArbalest?"Slow, heavy single-target light bolt.":"Single-target projectile.");
        string progress="";
        if(blessing>0)progress+=$"\nBlessed: +{blessing} damage on next attack.";
        return heading+"\n\n"+(form!=null?form.description+"\n\n":"")+effect+progress;
    }
    public static Vector2 Pointer
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Mouse.current?.position.ReadValue()??new Vector2(-999,-999);
#else
            return Input.mousePosition;
#endif
        }
    }
    public static void DrawTooltip(string text)
    {
        if(string.IsNullOrEmpty(text))return;
        var style=new GUIStyle(GUI.skin.box){fontSize=14,alignment=TextAnchor.UpperLeft,wordWrap=true,padding=new RectOffset(14,14,12,12)};
        style.normal.textColor=new Color(.94f,.95f,1);float width=Mathf.Min(350,Screen.width-24);
        float height=style.CalcHeight(new GUIContent(text),width);var p=Pointer;
        float x=p.x+20,y=Screen.height-p.y+18;if(x+width>Screen.width-8)x=p.x-width-18;
        var rect=new Rect(Mathf.Clamp(x,8,Screen.width-width-8),Mathf.Clamp(y,8,Mathf.Max(8,Screen.height-height-8)),width,height);
        int old=GUI.depth;GUI.depth=-1000;var color=GUI.color;GUI.color=new Color(.035f,.055f,.09f,.98f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(rect,text,style);GUI.color=color;GUI.depth=old;
    }
}

/// <summary>Works on disabled buttons too, so locked entries can explain their requirements.</summary>
public sealed class TowerHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    public Func<string> Content;
    private bool hovered;
    public void OnPointerEnter(PointerEventData e){hovered=true;}
    public void OnPointerExit(PointerEventData e){hovered=false;}
    private void OnDisable(){hovered=false;}
    private void OnGUI(){if(hovered&&Event.current.type==EventType.Repaint)TowerPresentation.DrawTooltip(Content?.Invoke());}
}
