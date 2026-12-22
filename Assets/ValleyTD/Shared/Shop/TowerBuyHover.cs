using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public sealed partial class TowerShop
{
    private RectTransform buyHover;
    private Image buyHoverPortrait;
    private RectTransform buyHoverPriceFrame;
    private const float HoverCardWidth=780;
    private float cardBodyHeight=250;
    private readonly Text[] buyHoverStatCaptions=new Text[3];
    private Text buyHoverTitle,buyHoverPrice,buyHoverStatus,buyHoverDescription;
    private readonly Text[] buyHoverStats=new Text[3],buyHoverAbilities=new Text[3];
    private readonly GameObject[] buyHoverRows=new GameObject[3];
    private readonly HudIcon[] buyHoverGlyphs=new HudIcon[3];
    private readonly Image[] buyHoverUpgradePortraits=new Image[3];
    private int buyHoverIndex=-1;
    private int placedDetailsCell=-1;
    private RectTransform placedUpgradeStrip;
    private string placedUpgradeKey;
    private float popupHeight=360;
    private TowerUpgradeState DetailsState(int cell)=>liveProgressionBoard?.UpgradeStates[cell]??progressionSnapshot?.upgradeStates?[cell];
    private float DetailsModifier(int cell,UpgradeStat stat)=>progression.shardUpgrades.Modifier(DetailsState(cell),stat);
    private float DetailsAura(int cell,bool speed=false)
    {
        if(liveProgressionBoard!=null)return speed?liveProgressionBoard.InfluenceSpeedBonus(cell):liveProgressionBoard.InfluenceDamageBonus(cell);
        if(progressionSnapshot==null||progression.Find(KindAt(cell))?.attack==TowerAttack.Support)return 0;
        float best=0;
        for(int source=0;source<tiles.Length;source++)
        {
            if(source==cell||!Occupied(source)||HexRange.Distance(tiles[source].GridPosition,tiles[cell].GridPosition)>1+Mathf.RoundToInt(DetailsModifier(source,UpgradeStat.AuraRadius)))continue;
            float contribution=progression.shardUpgrades.AuraContribution(KindAt(source),DetailsState(source),speed);
            best=Mathf.Max(best,contribution);
        }
        return best*(1+DetailsModifier(cell,UpgradeStat.IncomingBuff));
    }
    private void RefreshPlacedUpgradeIcons(bool placed)
    {
        if(!placed){if(placedUpgradeStrip!=null)placedUpgradeStrip.gameObject.SetActive(false);popupHeight=cardBodyHeight;buyHover.sizeDelta=new Vector2(HoverCardWidth,popupHeight);return;}
        var rules=progression.shardUpgrades;var state=DetailsState(placedDetailsCell);
        var applied=state?.applied??System.Array.Empty<string>();
        int capacity=rules.Capacity(state),used=rules.UsedSlots(state),empty=Mathf.Max(0,capacity-used);
        int count=applied.Length+empty,rows=Mathf.Max(1,Mathf.CeilToInt(count/7f));
        popupHeight=cardBodyHeight+36+rows*48;buyHover.sizeDelta=new Vector2(HoverCardWidth,popupHeight);
        string key=capacity+":"+cardBodyHeight+":"+string.Join("|",applied);
        if(placedUpgradeStrip!=null&&placedUpgradeKey==key){placedUpgradeStrip.gameObject.SetActive(true);return;}
        if(placedUpgradeStrip!=null){placedUpgradeStrip.gameObject.SetActive(false);Destroy(placedUpgradeStrip.gameObject);}
        placedUpgradeKey=key;
        placedUpgradeStrip=Panel("Applied upgrades",buyHover,Color.clear);
        placedUpgradeStrip.GetComponent<Image>().raycastTarget=false;
        Layout(placedUpgradeStrip,new Vector2(.34f,1),Vector2.one,new Vector2(0,-popupHeight+18),new Vector2(-22,-cardBodyHeight));
        var title=Label("Slots",placedUpgradeStrip,15,TextAnchor.UpperLeft);
        title.text="UPGRADES  "+used+" / "+capacity+" slots";title.raycastTarget=false;
        Layout(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(0,-24),Vector2.zero);
        for(int i=0;i<count;i++)
        {
            string id=i<applied.Length?applied[i]:null;
            var definition=id==null?null:rules.definitions.FirstOrDefault(d=>d.id==id);
            var chip=HoverFrame("Upgrade slot "+(i+1),placedUpgradeStrip);
            Layout(chip,new Vector2(0,1),new Vector2(0,1),new Vector2(i%7*50,-70-i/7*48),new Vector2(i%7*50+42,-28-i/7*48));
            chip.GetComponent<TowerBuyFrame>().raycastTarget=true;
            var glyph=definition==null
                ? (Graphic)HudIcon.Add(chip,HudIconKind.Crystal,new Color(.25f,.28f,.3f),0)
                : TowerPresentation.UpgradeGraphic(chip,definition,TowerPresentation.TraitColour(definition.shardTraits[0]),0,UpgradeGlyph(definition.modifiers[0].stat));
            Layout(glyph.rectTransform,Vector2.zero,Vector2.one,new Vector2(8,8),new Vector2(-8,-8));glyph.raycastTarget=false;
            chip.gameObject.AddComponent<TowerHover>().Content=()=>id==null?"Empty upgrade slot":definition==null?id:definition.name+"\n"+definition.description+"\n"+(definition.slotConsumption==0?"Uses no slot":definition.slotConsumption+" slot(s)");
        }
    }
    private OfferKind? traitHoverOffer;
    private readonly Vector3[] buyHoverCorners=new Vector3[4];
    private static readonly Color HoverBronze=new Color(.55f,.34f,.17f);

    private RectTransform HoverFrame(string name,Transform parent)
    {
        var frame=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TowerBuyFrame));
        frame.transform.SetParent(parent,false);
        frame.GetComponent<TowerBuyFrame>().color=HoverBronze;
        return (RectTransform)frame.transform;
    }
    private void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint||menuJournalMode||IsSpectating||selected>=0||HexToolActive||HexPlacementRequired||movingPlacedCell>=0)return;
        if(shopPanel==null||!shopPanel.gameObject.activeInHierarchy||treePanel!=null&&treePanel.activeInHierarchy||buyHover!=null&&buyHover.gameObject.activeInHierarchy)return;
        if(UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())return;
        var camera=Camera.main;if(camera==null)return;
        var tile=PickTile(camera.ScreenPointToRay(TowerPresentation.Pointer));if(tile==null)return;
        int cell=CellFor(tile);if(cell<0||!Occupied(cell))return;
        var form=progression.Find(KindAt(cell));if(form==null)return;
        TowerPresentation.DrawTooltip(form.name+"\n"+form.description);
    }
    private void BuildBuyHover()
    {
        buyHover=HoverFrame("Tower purchase details",uiRoot.transform);
        buyHover.anchorMin=buyHover.anchorMax=new Vector2(.5f,0);buyHover.pivot=new Vector2(.5f,0);
        buyHover.sizeDelta=new Vector2(HoverCardWidth,250);
        var group=buyHover.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
        var art=Panel("Tower artwork",buyHover,Color.clear);
        Layout(art,new Vector2(0,1),new Vector2(.3f,1),new Vector2(18,-150),new Vector2(-8,-14));
        buyHoverPortrait=HudIcon.Portrait(art,null,0);
        buyHoverDescription=Label("What this tower does",buyHover,17,TextAnchor.UpperLeft);
        buyHoverDescription.color=new Color(.9f,.92f,.85f);
        buyHoverDescription.horizontalOverflow=HorizontalWrapMode.Wrap;
        Layout(buyHoverDescription.rectTransform,new Vector2(.34f,1),Vector2.one,new Vector2(0,-94),new Vector2(-22,-50));
        var divider=Panel("Divider",buyHover,HoverBronze);
        Layout(divider,new Vector2(.31f,0),new Vector2(.31f,1),new Vector2(0,22),new Vector2(1,-22));
        buyHoverTitle=Label("Tower name",buyHover,32,TextAnchor.MiddleLeft);buyHoverTitle.fontStyle=FontStyle.Bold;
        Layout(buyHoverTitle.rectTransform,new Vector2(.34f,1),Vector2.one,new Vector2(0,-44),new Vector2(-22,-14));
        var price=HoverFrame("Price",buyHover);buyHoverPriceFrame=price;Layout(price,new Vector2(1,1),Vector2.one,new Vector2(-110,-44),new Vector2(-22,-14));
        var coin=HudIcon.Add(price,HudIconKind.Coin,new Color(1,.77f,.15f),0);
        Layout(coin.rectTransform,Vector2.zero,new Vector2(0,1),new Vector2(12,9),new Vector2(32,-9));
        buyHoverPrice=Label("Gold cost",price,26,TextAnchor.MiddleCenter);
        Layout(buyHoverPrice.rectTransform,Vector2.zero,Vector2.one,new Vector2(35,0),new Vector2(-5,0));
        HudIconKind[] statIcons={HudIconKind.Attack,HudIconKind.Refresh,HudIconKind.World};
        Color[] statColors={new Color(1,.35f,.2f),new Color(1,.8f,.2f),new Color(.4f,.8f,1)};
        for(int i=0;i<3;i++)
        {
            var stat=HoverFrame("Stat "+i,buyHover);
            Layout(stat,new Vector2(.38f+i*.195f,1),new Vector2(.565f+i*.195f,1),new Vector2(0,-112),new Vector2(0,-70));
            var glyph=HudIcon.Add(stat,statIcons[i],statColors[i],0);
            Layout(glyph.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(12,-12),new Vector2(36,12));
            buyHoverStats[i]=Label("Value",stat,21,TextAnchor.MiddleCenter);
            Layout(buyHoverStats[i].rectTransform,new Vector2(.66f,0),Vector2.one,new Vector2(0,5),new Vector2(-6,-5));
            buyHoverStats[i].fontSize=28;buyHoverStats[i].resizeTextForBestFit=false;buyHoverStats[i].horizontalOverflow=HorizontalWrapMode.Overflow;
            buyHoverStatCaptions[i]=Label("Stat caption",stat,18,TextAnchor.MiddleLeft);
            Layout(buyHoverStatCaptions[i].rectTransform,Vector2.zero,new Vector2(.66f,1),new Vector2(40,4),new Vector2(-2,-4));
            var row=HoverFrame("Ability "+i,buyHover);buyHoverRows[i]=row.gameObject;
            Layout(row,new Vector2(.38f,1),new Vector2(1,1),new Vector2(0,-181-i*66),new Vector2(-22,-123-i*66));
            var stripe=Panel("Faction accent",row,Color.white);
            Layout(stripe,Vector2.zero,new Vector2(0,1),new Vector2(7,9),new Vector2(11,-9));
            buyHoverGlyphs[i]=HudIcon.Add(row,HudIconKind.Star,Color.white,0);
            Layout(buyHoverGlyphs[i].rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(21,-18),new Vector2(57,18));
            buyHoverUpgradePortraits[i]=HudIcon.Portrait(row,null,0);
            Layout(buyHoverUpgradePortraits[i].rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(21,-18),new Vector2(57,18));
            buyHoverUpgradePortraits[i].raycastTarget=false;
            buyHoverAbilities[i]=Label("Ability",row,26,TextAnchor.MiddleLeft);
            buyHoverAbilities[i].resizeTextForBestFit=false;
            Layout(buyHoverAbilities[i].rectTransform,Vector2.zero,Vector2.one,new Vector2(71,5),new Vector2(-10,-5));
        }
        buyHoverStatus=Label("Availability",buyHover,13,TextAnchor.MiddleLeft);
        Layout(buyHoverStatus.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(25,11),new Vector2(-22,33));
        foreach(var graphic in buyHover.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
        buyHoverStatus.gameObject.AddComponent<Button>().onClick.AddListener(()=>
        {
            if(placedDetailsCell<0)return;
            var tile=tiles[placedDetailsCell];ClosePlacedDetails();OpenQuickUpgrade(tile);
        });
    }
    private void ShowBuyHover(int index)
    {
        if(placedDetailsCell>=0)return;
        traitHoverOffer=null;buyHoverIndex=index;
        if(buyHover==null)BuildBuyHover();
        buyHover.gameObject.SetActive(true);buyHover.SetAsLastSibling();RefreshBuyHover();
    }
    private void ShowTraitTowerHover(OfferKind offer)
    {
        HideJournalMonsterInfo();
        ClosePlacedDetails();
        buyHoverIndex=-1;traitHoverOffer=offer;
        if(buyHover==null)BuildBuyHover();
        ApplyJournalTheme(buyHover);
        buyHover.gameObject.SetActive(true);buyHover.SetAsLastSibling();RefreshBuyHover();
    }
    private void HideTraitTowerHover()
    {
        if(!traitHoverOffer.HasValue)return;
        traitHoverOffer=null;if(buyHover!=null)buyHover.gameObject.SetActive(false);
    }
    private void HideBuyHover(int index)
    {
        if(placedDetailsCell>=0||buyHoverIndex!=index)return;
        buyHoverIndex=-1;if(buyHover!=null)buyHover.gameObject.SetActive(false);
    }
    private void ClosePlacedDetails()
    {
        if(placedDetailsCell<0)return;
        placedDetailsCell=-1;
        if(buyHover==null)return;
        buyHover.gameObject.SetActive(false);
        buyHover.GetComponent<CanvasGroup>().blocksRaycasts=false;
        buyHover.GetComponent<CanvasGroup>().interactable=false;
        buyHover.GetComponent<TowerBuyFrame>().raycastTarget=false;
        buyHoverStatus.raycastTarget=false;
    }
    private void ShowPlacedDetails(HexTile tile)
    {
        int cell=CellFor(tile);if(cell<0)return;
        PlayInteractionSound("Select");
        ClosePlacedDetails();traitHoverOffer=null;buyHoverIndex=-1;placedDetailsCell=cell;
        if(quickUpgradePanel!=null)quickUpgradePanel.SetActive(false);
        if(buyHover==null)BuildBuyHover();
        buyHover.GetComponent<CanvasGroup>().blocksRaycasts=true;
        buyHover.GetComponent<CanvasGroup>().interactable=true;
        buyHover.GetComponent<TowerBuyFrame>().raycastTarget=true;
        buyHoverStatus.raycastTarget=true;
        buyHover.gameObject.SetActive(true);buyHover.SetAsLastSibling();RefreshBuyHover();
    }
    private void RefreshBuyHover()
    {
        bool placed=placedDetailsCell>=0;
        if(buyHover==null||buyHoverIndex<0&&!traitHoverOffer.HasValue&&!placed)return;
        if(placed&&(IsSpectating||!Occupied(placedDetailsCell))){ClosePlacedDetails();return;}
        if(traitHoverOffer.HasValue&&(treePanel==null||!treePanel.activeInHierarchy)){HideTraitTowerHover();return;}
        if(!traitHoverOffer.HasValue&&(!shopPanel.gameObject.activeInHierarchy||IsSpectating)){HideBuyHover(buyHoverIndex);return;}
        int index=buyHoverIndex;
        var offer=placed?progression.Find(KindAt(placedDetailsCell)).card:traitHoverOffer??(OfferKind)offers[index];var form=progression.Card(offer);

        float Mod(UpgradeStat stat)=>placed?DetailsModifier(placedDetailsCell,stat):0;
        var rows=new List<(string name,string text,HudIconKind icon)>();
        var upgrade=progression.shardUpgrades.Offer(offer);
        int trait=upgrade?.shardTraits[0]??form?.trait??BoardSimulation.ShardTrait(offer);
        var tint=trait>=0?TowerPresentation.TraitColour(trait):new Color(1,.8f,.3f);
        buyHoverPortrait.sprite=upgrade!=null?TowerPresentation.UpgradeIcon(upgrade):TowerPresentation.Icon(offer);buyHoverPortrait.enabled=buyHoverPortrait.sprite!=null;
        buyHoverDescription.text=form?.description??upgrade?.description??"";
        buyHoverTitle.text=upgrade?.name??form?.name??(BoardSimulation.IsShard(offer)?TowerPresentation.TraitName(trait)+" Shard":offer==OfferKind.HexBox?"Hex Loot Box":"Raise Hex");
        int price=placed||traitHoverOffer.HasValue?form?.price??0:GetPrice(index);
        buyHoverPrice.text=price.ToString();
        buyHoverStats[0].text=form==null?"-":form.damage.ToString();
        buyHoverStats[1].text=form==null||form.attack==TowerAttack.Support?"-":progression.shardUpgrades.AttackInterval(form,form.kind).ToString("0.##")+"s";
        buyHoverStats[2].text=form==null?"-":form.minimumRange>0?$"{form.minimumRange+1}-{form.range}":form.range.ToString();
        int hitDamage=form?.damage??0;
        if(placed&&form!=null)
        {
            int cell=placedDetailsCell;
            float bonus=liveProgressionBoard?.TowerDamageBonus[cell]??progressionSnapshot?.towerDamageBonus?[cell]??0;
            float empower=liveProgressionBoard?.EmpowerDamage(cell)??(progressionSnapshot?.empoweredHexes?[cell]==(int)HexEmpowerment.Power?progressionSnapshot.mazeSettings?.powerBonus??0:0);
            float aura=DetailsAura(cell);
            int damage=TowerCombatStats.Damage(form.damage,bonus,empower,aura)+TowerCombatStats.BaseBonus(form,Mod(UpgradeStat.FlatLight));
            hitDamage=damage;
            buyHoverStats[0].text=damage.ToString();
            float speed=(progressionSnapshot?.towerSpeedBonus?[cell]??0)+DetailsAura(cell,true);
            speed+=DetailsState(cell)?.momentum??0;
            if(DetailsState(cell)?.killSpeedRemaining>0)speed+=Mod(UpgradeStat.KillSpeed);
            if(progressionSnapshot?.empoweredHexes?[cell]==(int)HexEmpowerment.Haste)speed+=progressionSnapshot.mazeSettings?.hasteBonus??0;
            float interval=liveProgressionBoard?.AttackInterval(cell)??progression.shardUpgrades.AttackInterval(form,form.kind,speed);
            buyHoverStats[1].text=form.attack==TowerAttack.Support?"-":interval.ToString("0.##")+"s";
            TowerRange.Read(tiles[cell].TowerSlot.Tower,out int maximum,out int minimum);
            buyHoverStats[2].text=minimum>0?$"{minimum+1}-{maximum}":maximum.ToString();
        }
        if(form!=null)
        {
            if(form.UsesCharge&&form.attack==TowerAttack.Splash)
            {
                rows.Add(("Charged Magic",$"{buyHoverStats[1].text} charge - prefers high-health enemies",HudIconKind.Crystal));
                rows.Add(("Small Splash",$"{form.splashDamageFraction:P0} secondary damage - {progression.shardUpgrades.BlastRadius(form,Mod(UpgradeStat.AreaRadius)):0.##} radius",HudIconKind.Attack));
            }
            else if(form.attack==TowerAttack.RunePulse)
            {
                rows.Add(("Rune Pulse",$"{buyHoverStats[1].text} charge - marks all enemies in range",HudIconKind.Crystal));
                rows.Add(("Rune Stacks",$"Up to {form.maxRuneStacks} - non-magic hits trigger {form.runeDamage} bonus magic damage",HudIconKind.Attack));
            }
            else if(ValleyTD.Towers.Behaviors.TowerBehaviors.Influence(form.kind)!=null)
                rows.Add(("Holy Aura",$"+{ValleyTD.Towers.Behaviors.TowerBehaviors.NativeAura(form.kind,false,Mod(UpgradeStat.EffectStrength))+Mod(UpgradeStat.AuraDamage):P0} damage / +{ValleyTD.Towers.Behaviors.TowerBehaviors.NativeAura(form.kind,true,Mod(UpgradeStat.EffectStrength))+Mod(UpgradeStat.AuraSpeed):P0} speed - radius {1+Mathf.RoundToInt(Mod(UpgradeStat.AuraRadius))}",HudIconKind.Star));
            else if(form.attack==TowerAttack.HexLight)
            {
                rows.Add(("Illumination",$"{form.damage} damage/s - {ValleyTD.Towers.Behaviors.SunspireBehavior.Duration:0.#}s duration",HudIconKind.Star));
                rows.Add(("Exposing Light",$"Enemies take +{ValleyTD.Towers.Behaviors.SunspireBehavior.DamageTakenBonus:P0} tower damage",HudIconKind.Attack));
            }
            else if(form.attack==TowerAttack.Pierce)rows.Add(("Piercing Shot","Hits every enemy along its firing lane",HudIconKind.Attack));
            else if(form.attack==TowerAttack.Splash)rows.Add((form.hitPolicy==TowerHitPolicy.Poison?"Spore Burst":"Area Blast",$"{progression.shardUpgrades.BlastRadius(form,Mod(UpgradeStat.AreaRadius)):0.##} splash radius",form.hitPolicy==TowerHitPolicy.Poison?HudIconKind.Mushroom:HudIconKind.Attack));
            else if(form.targetFilter!=TowerTargetFilter.Unslowed)rows.Add(("Focused Shot",form.targetFilter==TowerTargetFilter.Unpoisoned?"Single target; only attacks unpoisoned enemies":"Single-target attack",HudIconKind.Attack));
            if(form.slowMultiplier<1&&form.slowDuration>0)rows.Add(("Slowing Hit",$"Slow: {1-TowerCombatStats.SlowMultiplier(form,Mod(UpgradeStat.EffectStrength)):P0} - {form.slowDuration*(1+Mod(UpgradeStat.EffectDuration)):0.#}s",HudIconKind.Refresh));
            var rules=progression.shardUpgrades;
            if(form.hitPolicy==TowerHitPolicy.Poison||Mod(UpgradeStat.PoisonDamage)>0)
            {
                int tick=rules.TickDamage(hitDamage,form.hitPolicy==TowerHitPolicy.Poison,Mod(UpgradeStat.PoisonDamage),Mod(UpgradeStat.DotDamage));
                float duration=rules.TickDuration(false,Mod(UpgradeStat.EffectDuration));
                rows.Insert(0,("Poison",$"Poison: {tick/rules.TickInterval(Mod(UpgradeStat.TickRate)):0.#} dmg/s - {duration:0.#}s",HudIconKind.Mushroom));
            }
            float capacity=rules.ResourceCapacity(form,Mod(UpgradeStat.ResourceCapacity));
            if(form.resource==TowerResource.Seeds)
            {
                float rate=rules.SeedReloadRate(form,Mod(UpgradeStat.ResourceRecovery));
                rows.Add(("Seed Cycle",$"{capacity:0.#} shots - {rate:0.##}/s regrowth; "+(rules.seedsAreStoredShots?"reloads while idle":"seeds boost damage"),HudIconKind.Build));
            }
            if(form.resource==TowerResource.Heat)
            {
                rows.Add(("Overheating",$"{rules.HeatPerShot(Mod(UpgradeStat.ResourceEfficiency)):0.#} heat/shot - {capacity:0.#} capacity",HudIconKind.Attack));
                rows.Add(("Cooling",$"{rules.CoolingRate(true,Mod(UpgradeStat.ResourceRecovery)):0.#} heat/s while overheated - resumes when fully cooled",HudIconKind.Refresh));
            }
            if(form.trait==1)rows.Add(("Critical Hits",$"{Mathf.Clamp01(rules.baseCriticalChance+Mod(UpgradeStat.CriticalChance)):P0} chance - {rules.baseCriticalMultiplier+Mod(UpgradeStat.CriticalDamage):0.##}x damage",HudIconKind.Paw));
        }
        else if(upgrade!=null)rows.Add(("Applies to compatible towers",upgrade.slotConsumption==0?"Does not consume an upgrade slot.":"Uses "+upgrade.slotConsumption+" upgrade slot(s).",HudIconKind.Crystal));
        else rows.Add((BoardSimulation.IsShard(offer)?"Choose an Upgrade":"Shop Item",CardDetails(index),BoardSimulation.IsShard(offer)?HudIconKind.Crystal:HudIconKind.Hexagon));
        bool journal=menuJournalMode||traitHoverOffer.HasValue;
        buyHoverPriceFrame.gameObject.SetActive(!journal&&!placed);
        Layout(buyHoverTitle.rectTransform,new Vector2(.34f,1),Vector2.one,new Vector2(0,-44),new Vector2(journal||placed?-22:-120,-14));
        buyHoverStatCaptions[0].text=form?.attack==TowerAttack.RunePulse?"RUNE DAMAGE":form?.attack==TowerAttack.Support?"SUPPORT":"DAMAGE";
        buyHoverStatCaptions[1].text=form?.UsesCharge==true?"CHARGE":"INTERVAL";
        buyHoverStatCaptions[2].text=form?.attack==TowerAttack.Support?"AURA RANGE":"RANGE";
        if(form?.attack==TowerAttack.RunePulse)buyHoverStats[0].text=form.runeDamage.ToString();
        if(form?.attack==TowerAttack.Support){buyHoverStats[0].text="—";buyHoverStats[2].text="Adjacent";}
        if(upgrade!=null)
        {
            buyHoverStatCaptions[0].text="TIER";buyHoverStats[0].text=upgrade.tier.ToString();
            buyHoverStatCaptions[1].text="SLOTS";buyHoverStats[1].text=upgrade.slotConsumption.ToString();
            buyHoverStatCaptions[2].text="AFFINITY";buyHoverStats[2].text=progression.shardUpgrades.upgradeAffinity[(int)upgrade.tier].ToString();
        }
        buyHoverDescription.fontSize=26;buyHoverDescription.resizeTextForBestFit=false;
        float descriptionHeight=Mathf.Max(54,buyHoverDescription.preferredHeight);
        Layout(buyHoverDescription.rectTransform,new Vector2(.34f,1),Vector2.one,new Vector2(0,-50-descriptionHeight),new Vector2(-22,-50));
        float effectTop=50+descriptionHeight+12;
        int effectCount=Mathf.Min(3,rows.Count);
        float effectBottom=effectTop;

        for(int i=0;i<3;i++)
        {
            Layout((RectTransform)buyHoverStats[i].transform.parent,new Vector2(0,1),new Vector2(.3f,1),new Vector2(18,-214-i*62),new Vector2(-8,-158-i*62));

            buyHoverRows[i].SetActive(i<rows.Count);if(i>=rows.Count)continue;
            buyHoverAbilities[i].text="<b>"+rows[i].name+"</b>\n"+rows[i].text;
            float rowHeight=Mathf.Max(76,buyHoverAbilities[i].preferredHeight+16);
            Layout((RectTransform)buyHoverRows[i].transform,new Vector2(.34f,1),Vector2.one,new Vector2(0,-effectBottom-rowHeight),new Vector2(-22,-effectBottom));
            effectBottom+=rowHeight+6;
            Sprite upgradeSprite=null;
            buyHoverGlyphs[i].gameObject.SetActive(upgradeSprite==null);
            buyHoverUpgradePortraits[i].gameObject.SetActive(upgradeSprite!=null);
            buyHoverUpgradePortraits[i].sprite=upgradeSprite;
            buyHoverGlyphs[i].Kind=rows[i].icon;buyHoverGlyphs[i].color=tint;buyHoverGlyphs[i].SetVerticesDirty();
            buyHoverRows[i].transform.Find("Faction accent").GetComponent<Image>().color=tint;
        }
        cardBodyHeight=Mathf.Max(340,effectBottom)+14+(journal?0:30);
        RefreshPlacedUpgradeIcons(placed);
        buyHoverStatus.text=menuJournalMode?($"Tower Journal - Requires {form?.affinityRequired??0} affinity - Browse only"):placed?"Manage tower - upgrades, move or remove  |  Click outside or Esc to close":traitHoverOffer.HasValue?($"{(earnedAffinities[form.trait]>=form.affinityRequired?"Unlocked":"Locked")} - Requires {form.affinityRequired} affinity - Find this tower in the shop"):sold[index]?"SOLD - refresh the shop":!CardReady(index)?$"Requires {form?.affinityRequired??progression.shardUpgrades.ShardAffinity} affinity":Gold<GetPrice(index)?$"Need {GetPrice(index)-Gold} more gold":upgrade!=null?"Click to select - apply to a compatible tower":"";
        buyHoverStatus.gameObject.SetActive(!journal);
        // Keep detailed cards in the unused bottom-left corner.
        var canvas=(RectTransform)uiRoot.transform;
        float width=canvas.rect.width-24, bottom=12;
        if(!menuJournalMode && shopPanel!=null && shopPanel.gameObject.activeInHierarchy)
        {
            shopPanel.GetWorldCorners(buyHoverCorners);
            float left=canvas.InverseTransformPoint(buyHoverCorners[0]).x-canvas.rect.xMin;
            if(left>24) width=Mathf.Min(width,left-24);
            else bottom=canvas.InverseTransformPoint(buyHoverCorners[1]).y-canvas.rect.yMin+12;
        }
        float scale=Mathf.Max(0,Mathf.Min(.7f,width/HoverCardWidth,(canvas.rect.height-bottom-12)/popupHeight));
        buyHover.anchorMin=buyHover.anchorMax=Vector2.zero;buyHover.pivot=Vector2.zero;
        buyHover.localScale=Vector3.one*scale;
        buyHover.anchoredPosition=new Vector2(12,bottom);
    }
}

// Clipped bronze corners and a dark inset, without a new texture dependency.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TowerBuyFrame : MaskableGraphic
{
    public bool JournalSurface,StoneFrame,Selected;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var r=rectTransform.rect;
        if(JournalSurface)
        {
            var gold=new Color(.92f,.69f,.32f,1)*color;
            if(StoneFrame)
            {
                Draw(mesh,r,new Color(.32f,.36f,.33f,1),20);
                Draw(mesh,new Rect(r.x+5,r.y+5,r.width-10,r.height-10),new Color(.19f,.24f,.22f,1),18);
                Draw(mesh,new Rect(r.x+10,r.y+10,r.width-20,r.height-20),new Color(.035f,.09f,.095f,.99f),14);
                Draw(mesh,new Rect(r.x+115,r.y+8,r.width-230,1),gold,0);
                Draw(mesh,new Rect(r.x+115,r.yMax-9,r.width-230,1),gold,0);
                Diamond(mesh,new Vector2(r.center.x,r.y+9),7,gold);
                Diamond(mesh,new Vector2(r.center.x,r.yMax-9),8,gold);
            }
            else
            {
                Draw(mesh,r,gold,9);
                Draw(mesh,new Rect(r.x+1.5f,r.y+1.5f,r.width-3,r.height-3),Selected?new Color(.23f,.33f,.25f,.99f):new Color(.07f,.15f,.15f,.99f),8);
            }
            return;
        }
        Draw(mesh,r,color,10);
        Draw(mesh,new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(.045f,.055f,.075f,.99f),9);
    }
    private static void Diamond(VertexHelper mesh,Vector2 centre,float size,Color tint)
    {
        int first=mesh.currentVertCount;
        foreach(var p in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left})mesh.AddVert(centre+p*size,tint,Vector2.zero);
        mesh.AddTriangle(first,first+1,first+2);mesh.AddTriangle(first,first+2,first+3);
    }
    private static void Draw(VertexHelper mesh,Rect r,Color color,float corner)
    {
        float c=Mathf.Min(corner,Mathf.Min(r.width,r.height)*.25f);int first=mesh.currentVertCount;
        Vector2[] p={new Vector2(r.x+c,r.y),new Vector2(r.xMax-c,r.y),new Vector2(r.xMax,r.y+c),new Vector2(r.xMax,r.yMax-c),new Vector2(r.xMax-c,r.yMax),new Vector2(r.x+c,r.yMax),new Vector2(r.x,r.yMax-c),new Vector2(r.x,r.y+c)};
        foreach(var point in p)mesh.AddVert(point,color,Vector2.zero);
        for(int i=1;i<p.Length-1;i++)mesh.AddTriangle(first,first+i,first+i+1);
    }
}
