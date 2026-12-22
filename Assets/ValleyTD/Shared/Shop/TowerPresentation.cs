using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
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
    private static Texture2D runekeeperSheet;
    private static readonly Sprite[] runekeeperArt=new Sprite[4];
    private static Sprite RunekeeperArt(int quadrant)
    {
        if(runekeeperArt[quadrant]!=null)return runekeeperArt[quadrant];
        if(runekeeperSheet==null)runekeeperSheet=Resources.Load<Texture2D>("UI/Runekeepers/RK_Shared_TowerSheet");
        if(runekeeperSheet==null)return null;
        float width=runekeeperSheet.width*.5f,height=runekeeperSheet.height*.5f;
        return runekeeperArt[quadrant]=Sprite.Create(runekeeperSheet,new Rect(quadrant%2*width,quadrant<2?height:0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    public static Sprite TraitIcon(int trait)=>trait==0?JusticarArt(0):trait==1?WildfangArt(0):trait==2?RunekeeperArt(0):trait==3?SporebornArt(0):trait==4?ScraplingArt(0):null;
    private static Texture2D scraplingSheet;
    private static readonly Sprite[] scraplingArt=new Sprite[4];
    private static Sprite ScraplingArt(int quadrant)
    {
        if(scraplingArt[quadrant]!=null)return scraplingArt[quadrant];
        if(scraplingSheet==null)scraplingSheet=Resources.Load<Texture2D>("UI/Scraplings/scraplings0");
        if(scraplingSheet==null)return null;
        float width=scraplingSheet.width*.5f,height=scraplingSheet.height*.5f;
        return scraplingArt[quadrant]=Sprite.Create(scraplingSheet,new Rect(quadrant%2*width,quadrant<2?height:0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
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
    public static Sprite UpgradeIcon(ShardUpgradeDefinition definition)=>definition==null?null:
        UpgradeIconCatalog.Load(definition.iconResource)??TraitIcon(definition.shardTraits[0]);
    public static Graphic UpgradeGraphic(Transform parent,ShardUpgradeDefinition definition,Color colour,float inset,HudIconKind fallback)
    {
        var sprite=UpgradeIcon(definition);
        if(sprite==null)return HudIcon.Add(parent,fallback,colour,inset);
        var image=HudIcon.Portrait(parent,sprite,inset);image.color=Color.white;return image;
    }
    public static string Name(TowerKind kind,TowerProgressionSettings settings)=>settings.Find(kind)?.name??(kind==TowerKind.Paladin?"Paladin":kind==TowerKind.Wildfang?"Wildfang":kind==TowerKind.Runekeeper?"Runekeeper":kind.ToString());
    public static TowerKind Kind(OfferKind offer,TowerProgressionSettings settings)=>settings.Card(offer)?.kind??TowerStats.FromOffer(offer);
    public static string IconResource(OfferKind offer) => offer switch
    {
        OfferKind.ArrowTower => "UI/Towers/JC_T1_Watchtower_Icon",
        OfferKind.JusticarWatchtower => "UI/Towers/JC_T1_Watchtower_Icon_Alternate",
        OfferKind.WildfangTower => "UI/Towers/WF_T1_Lookout_Icon",
        OfferKind.ArcaneBurst => "UI/Towers/RK_T2_ArcaneBurst_Icon",
        OfferKind.RuneWeaver => "UI/Towers/RK_T3_RuneWeaver_Icon",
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
        if(offer==OfferKind.ScraplingBoltwatch||offer==OfferKind.ScraplingBoomcannon||offer==OfferKind.ScraplingSawspitter)return ScraplingArt(offer==OfferKind.ScraplingBoltwatch?1:offer==OfferKind.ScraplingBoomcannon?2:3);
        int runeQuadrant=offer==OfferKind.RunekeeperTower?1:offer==OfferKind.ArcaneBurst?2:offer==OfferKind.RuneWeaver?3:-1;
        if(runeQuadrant>=0){var sheetPortrait=RunekeeperArt(runeQuadrant);if(sheetPortrait!=null)return sheetPortrait;}
        if(offer==OfferKind.ArcaneBurst||offer==OfferKind.RuneWeaver){var portrait=Resources.Load<Sprite>(IconResource(offer));if(portrait!=null)return portrait;}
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
        if(price>=0)heading+=$"  Â·  {price} gold";
        int damage=Mathf.RoundToInt((form?.damage??TowerStats.Damage(kind))*multiplier);
        float interval=settings.shardUpgrades.AttackInterval(form,kind,speedBonus),range=HexRange.Empowered(form?.range??TowerStats.Range(kind),rangeBonus);
        string rangeText=form!=null&&form.minimumRange>0?$"{form.minimumRange+1:0.##}-{range:0.##} hex rings (cannot hit the inner {form.minimumRange} rings)":$"{range:0.##} hex rings";
        string effect=form?.attack==TowerAttack.HexLight?$"Illuminates one hex within {range:0} hex rings, checking enemy counts every {interval:0.##}s.\nMaintains the busiest eligible hex; ties keep the current target.\nDeals {damage} base light damage each second. Enemies inside take +40% damage from towers. Illumination does not stack.":ValleyTD.Towers.Behaviors.TowerBehaviors.Influence(kind)!=null?$"Holy aura: +{ValleyTD.Towers.Behaviors.SanctuaryBehavior.DamageBonus:P0} damage and +{ValleyTD.Towers.Behaviors.SanctuaryBehavior.AttackSpeedBonus:P0} attack speed to every attacking tower on the six touching hexes.\nWorks across all factions and hex heights. Multiple Sanctuaries do not stack. This tower does not attack.":form?.attack==TowerAttack.Support?$"Bless one nearby attacker every {interval:0.##}s.\n+{Mathf.RoundToInt(form.blessingDamage*multiplier)} damage on its next attack; range {form.blessingRange:0.##}.\nBlessings do not stack. This tower does not attack.":
            $"{damage} damage every {interval:0.##}s  Â·  Range {rangeText}\n"+(form?.attack==TowerAttack.Splash?$"Area blast: radius {form.splashRadius:0.##}.":form?.attack==TowerAttack.Pierce||kind==TowerKind.Ballista?"Pierces every creature along the shot's line.":form?.attack==TowerAttack.Beam?"Rapid single-target magic beam.":kind==TowerKind.Wildfang?"Fast single-target nature shots.":kind==TowerKind.SunArbalest?"Slow, heavy single-target light bolt.":"Single-target projectile.");
        if(form?.UsesCharge==true&&form.attack==TowerAttack.Splash)effect=$"Charges for {interval:0.##}s, then fires {damage} magic damage at one high-health target.\nSmall splash: {form.splashDamageFraction:P0} damage within {form.splashRadius:0.##} world units. Range {rangeText}.";
        if(form?.attack==TowerAttack.RunePulse)effect=$"Charges for {interval:0.##}s, then marks every enemy within {rangeText}.\nUp to {form.maxRuneStacks} Runes per enemy. Non-magical tower hits consume one Rune for {form.runeDamage} bonus magic damage. Magic hits preserve Runes; triggered damage cannot chain.";
        string progress="";
        if(form!=null)
        {
            var rules=settings.shardUpgrades;
            if(form.slowMultiplier<1&&form.slowDuration>0)progress+=$"\nHits slow movement by {1-form.slowMultiplier:P0} for {form.slowDuration:0.#}s.";
            if(form.trait==1)progress+=$"\nCritical hits: {rules.baseCriticalChance:P0} chance to deal {rules.baseCriticalMultiplier:0.##}x damage before upgrades.";
            if(form.hitPolicy==TowerHitPolicy.Poison)
                progress+=$"\nPoison: {rules.TickDamage(damage)/rules.TickInterval():0.#} damage/s for {rules.TickDuration(false):0.#}s. Repeated hits refresh this tower's poison; different towers can contribute separately.";
            if(form.resource==TowerResource.Seeds)
            {
                progress+=rules.seedsAreStoredShots?$"\nSeeds: stores {rules.ResourceCapacity(form):0.#} shots. Fires stored shots every {interval:0.##}s, then reloads one seed every {1f/Mathf.Max(.001f,rules.SeedReloadRate(form)):0.##}s while not firing.":$"\nSeeds: up to {rules.ResourceCapacity(form):0.#}; regrows {rules.seedGrowthRate:0.#}/s and boosts damage.";
            }
            if(form.resource==TowerResource.Heat)progress+=$"\nHeat: +{rules.HeatPerShot():0.#} per shot, {rules.ResourceCapacity(form):0.#} capacity. At capacity, firing stops until fully cooled ({rules.CoolingRate(true):0.#} heat/s while overheated; {rules.ResourceCapacity(form)/rules.CoolingRate(true):0.##}s downtime before upgrades).";
        }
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
    public static Rect DrawTooltip(string text,ShardUpgradeDefinition[] upgrades=null,Vector2? anchor=null)
    {
        if(string.IsNullOrEmpty(text))return default;
        var style=new GUIStyle(GUI.skin.box){font=PlaytestUi.SoftFont,fontSize=14,alignment=TextAnchor.UpperLeft,wordWrap=true,padding=new RectOffset(14,14,12,12)};
        style.normal.textColor=new Color(.94f,.95f,1);float width=Mathf.Min(350,Screen.width-24);
        float height=style.CalcHeight(new GUIContent(text),width)+(upgrades?.Length>0?32:0);var p=anchor??Pointer;
        float x=p.x+20,y=Screen.height-p.y+18;if(x+width>Screen.width-8)x=p.x-width-18;
        if(!anchor.HasValue){x=12;y=Screen.height-height-12;}
        var rect=new Rect(Mathf.Clamp(x,8,Screen.width-width-8),Mathf.Clamp(y,8,Mathf.Max(8,Screen.height-height-8)),width,height);
        int old=GUI.depth;GUI.depth=-1000;var color=GUI.color;GUI.color=new Color(.035f,.055f,.09f,.98f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(rect,text,style);GUI.color=color;GUI.depth=old;
        string detail=null;
        if(upgrades!=null)
        {
            for(int i=0;i<upgrades.Length;i++)
            {
                var d=upgrades[i];var icon=new Rect(rect.x+15+i*24,rect.yMax-26,15,15);var matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(45,icon.center);GUI.color=TraitColour(d.shardTraits[0]);GUI.DrawTexture(icon,Texture2D.whiteTexture);GUI.matrix=matrix;GUI.color=color;
                if(icon.Contains(new Vector2(Pointer.x,Screen.height-Pointer.y)))detail=d.name+"\n"+d.description;
            }
        }
        if(detail!=null)DrawTooltip(detail);
        return rect;
    }
    public static Rect DrawUpgradeTooltip(ShardUpgradeDefinition definition)
    {
        if(definition==null)return default;
        float width=Mathf.Min(400,Screen.width-16),padding=16,iconSize=Mathf.Min(96,(width-padding*2)*.3f);
        float textWidth=width-padding*2-iconSize-16;
        var titleStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=18,fontStyle=FontStyle.Bold,wordWrap=true};
        titleStyle.normal.textColor=new Color(.98f,.79f,.38f);
        var descriptionStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=14,wordWrap=true};descriptionStyle.normal.textColor=new Color(.92f,.94f,.9f);
        var footerStyle=new GUIStyle(descriptionStyle){fontSize=11};footerStyle.normal.textColor=new Color(.64f,.7f,.68f);
        float titleHeight=Mathf.Max(22,titleStyle.CalcHeight(new GUIContent(definition.name),textWidth));
        float descriptionHeight=descriptionStyle.CalcHeight(new GUIContent(definition.description),textWidth);
        float height=padding*2+Mathf.Max(iconSize,titleHeight+8+descriptionHeight+28);
        Vector2 pointer=Pointer;float x=pointer.x+20,y=Screen.height-pointer.y+18;if(x+width>Screen.width-8)x=pointer.x-width-18;
        var rect=new Rect(Mathf.Clamp(x,8,Mathf.Max(8,Screen.width-width-8)),Mathf.Clamp(y,8,Mathf.Max(8,Screen.height-height-8)),width,height);
        int oldDepth=GUI.depth;var oldColor=GUI.color;GUI.depth=-1000;
        GUI.color=new Color(.55f,.42f,.22f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=new Color(.035f,.075f,.075f,.99f);GUI.DrawTexture(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),Texture2D.whiteTexture);
        GUI.color=TraitColour(definition.shardTraits[0]);GUI.DrawTexture(new Rect(rect.x+5,rect.y+12,2,rect.height-24),Texture2D.whiteTexture);GUI.color=Color.white;
        var iconRect=new Rect(rect.x+padding,rect.y+padding,iconSize,iconSize);var sprite=UpgradeIcon(definition);
        if(sprite!=null)GUI.DrawTexture(iconRect,sprite.texture,ScaleMode.ScaleToFit,true);
        else{var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(45,iconRect.center);GUI.color=TraitColour(definition.shardTraits[0]);GUI.DrawTexture(iconRect,Texture2D.whiteTexture);GUI.matrix=matrix;GUI.color=Color.white;}
        float textX=iconRect.xMax+16;
        GUI.Label(new Rect(textX,rect.y+padding,textWidth,titleHeight),definition.name,titleStyle);
        GUI.Label(new Rect(textX,rect.y+padding+titleHeight+8,textWidth,descriptionHeight),definition.description,descriptionStyle);
        string slots=definition.slotConsumption==0?"NO SLOT COST":definition.slotConsumption+" SLOT"+(definition.slotConsumption==1?"":"S");
        GUI.Label(new Rect(textX,rect.yMax-padding-16,textWidth,18),definition.tier.ToString().ToUpperInvariant()+"  ·  "+slots,footerStyle);
        GUI.color=oldColor;GUI.depth=oldDepth;return rect;
    }
}

/// <summary>Works on disabled buttons too, so locked entries can explain their requirements.</summary>
public sealed class TowerHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerClickHandler
{
    public Func<string> Content;
    public Action HoverStarted,HoverEnded,DisabledClicked;
    public ShardUpgradeDefinition Upgrade;
    public bool CustomPopup;
    private bool hovered;
    public void OnPointerClick(PointerEventData e)
    {
        if(e.button!=PointerEventData.InputButton.Left)return;
        var button=GetComponent<Button>();if(button!=null&&!button.IsInteractable())DisabledClicked?.Invoke();
    }
    public void OnPointerEnter(PointerEventData e){hovered=true;HoverStarted?.Invoke();}
    public void OnPointerExit(PointerEventData e){hovered=false;HoverEnded?.Invoke();}
    private void OnDisable(){hovered=false;HoverEnded?.Invoke();}
    private void OnGUI()
    {
        if(!hovered||CustomPopup||Event.current.type!=EventType.Repaint)return;
        if(Upgrade!=null)TowerPresentation.DrawUpgradeTooltip(Upgrade);
        else TowerPresentation.DrawTooltip(Content?.Invoke());
    }
}
