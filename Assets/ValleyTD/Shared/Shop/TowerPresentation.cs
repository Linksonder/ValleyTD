using System;
using UnityEngine;
using UnityEngine.EventSystems;
using ValleyTD.Match;

/// <summary>Shared vocabulary and detail content for cards, tree nodes and placed towers.</summary>
public static class TowerPresentation
{
    public static readonly Color JusticarColour=new Color(.35f,.65f,1f);
    private static readonly TowerFormDefinition[] roster=TowerProgressionSettings.Defaults();
    private static readonly Sprite[] icons=new Sprite[TowerStats.CardCount];
    public static int Tier(TowerKind kind)=>Array.Find(roster,f=>f.kind==kind)?.tier??1;
    public static int Trait(TowerKind kind)=>Array.Find(roster,f=>f.kind==kind)?.trait??(kind==TowerKind.Paladin?0:4);
    public static string TraitName(int trait)=>new[]{"JUSTICARS","WILDFANG","RUNEKEEPERS","SPOREBORN","SIEGE"}[trait];
    public static Color TraitColour(int trait)=>trait==0?JusticarColour:trait==1?new Color(.5f,.8f,.3f):trait==2?new Color(.7f,.45f,1):trait==3?new Color(.78f,.36f,1f):new Color(.8f,.62f,.45f);
    public static string Name(TowerKind kind,TowerProgressionSettings settings)=>settings.Find(kind)?.name??(kind==TowerKind.Paladin?"Paladin":kind==TowerKind.Wildfang?"Wildfang":kind==TowerKind.Runekeeper?"Runekeeper":kind.ToString());
    public static TowerKind Kind(OfferKind offer,TowerProgressionSettings settings)=>settings.Card(offer)?.kind??TowerStats.FromOffer(offer);
    public static Sprite Icon(OfferKind offer)
    {
        int i=(int)offer;if(icons[i]==null){var form=Array.Find(roster,f=>f.card==offer);var art=form==null?offer:form.trait==0?OfferKind.ArrowTower:form.trait==1?OfferKind.WildfangTower:form.trait==3?OfferKind.SporebornTower:OfferKind.RunekeeperTower;icons[i]=Resources.Load<Sprite>("UI/Towers/"+art);}return icons[i];
    }
    public static OfferKind Card(TowerKind kind,TowerProgressionSettings settings)=>settings.Find(kind)?.card??(kind==TowerKind.Wildfang?OfferKind.WildfangTower:kind==TowerKind.Runekeeper?OfferKind.RunekeeperTower:kind==TowerKind.Cannon?OfferKind.CannonTower:kind==TowerKind.Ballista?OfferKind.BallistaTower:OfferKind.ArrowTower);
    public static string Details(TowerKind kind,TowerProgressionSettings settings,int level=1,int shards=0,int blessing=0,int price=-1,float damageBonus=0,float speedBonus=0)
    {
        var form=settings.Find(kind);bool justicar=form!=null;
        float multiplier=1+damageBonus;
        string heading=$"{Name(kind,settings)}\n{TraitName(Trait(kind))}";
        if(price>=0)heading+=$"  ·  {price} gold";
        int damage=Mathf.RoundToInt((form?.damage??TowerStats.Damage(kind))*multiplier);
        float interval=(form?.interval??TowerStats.Interval(kind))/(1+speedBonus),range=form?.range??TowerStats.Range(kind);
        string effect=form?.attack==TowerAttack.Support?$"Bless one nearby attacker every {interval:0.##}s.\n+{Mathf.RoundToInt(form.blessingDamage*multiplier)} damage on its next attack; range {form.blessingRange:0.##}.\nBlessings do not stack. This tower does not attack.":
            $"{damage} damage every {interval:0.##}s  ·  Range {range:0.##}\n"+(form?.attack==TowerAttack.Splash?$"Area blast: radius {form.splashRadius:0.##}.":form?.attack==TowerAttack.Pierce||kind==TowerKind.Ballista?"Pierces every creature along the shot's line.":form?.attack==TowerAttack.Beam?"Rapid single-target magic beam.":kind==TowerKind.Wildfang?"Fast single-target nature shots.":kind==TowerKind.SunArbalest?"Slow, heavy single-target light bolt.":"Single-target projectile.");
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
