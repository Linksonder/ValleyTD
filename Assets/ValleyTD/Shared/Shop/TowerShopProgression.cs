using System;

using System.Linq;

using UnityEngine;

using UnityEngine.UI;

using ValleyTD.Match;

using ValleyTD.Towers;



public sealed partial class TowerShop

{

    private TowerProgressionSettings progression=new TowerProgressionSettings();

    private BoardSimulation liveProgressionBoard;

    private BoardSnapshot progressionSnapshot;

    private int affinity,unlockedAffinity;

    private int[] earnedAffinities=new int[TowerStats.TraitCount];

    private GameObject treePanel;

    private Text treeText,treeLegend;

    private int treeTrait;

    private readonly GameObject[] affinityEntries=new GameObject[5];

    private readonly Text[] affinityLabels=new Text[5];

    private readonly System.Collections.Generic.List<(TowerKind kind,Image icon,GameObject locked)> treeNodes=new System.Collections.Generic.List<(TowerKind,Image,GameObject)>();

    private RectTransform treeBody;

    private string UpgradeDetails(ShardUpgradeDefinition d)=>d.name+"\n"+TowerPresentation.TraitName(d.shardTraits[0])+" Â· "+d.description+
        $"\nRequires {progression.shardUpgrades.upgradeAffinity[(int)d.tier]} affinity Â· {d.goldCost} gold\n"+
        (d.slotConsumption==0?"Consumes no slot":$"Uses {d.slotConsumption} upgrade slot")+
        (d.required==TowerCapability.None?"":$"\nRequires: {d.required}")+
        (d.functional?"\nSelect, then click a compatible tower. Gold is charged on valid placement.":"\nNot yet offered: mechanics or balance parameters pending.");
    private int CellFor(HexTile tile)=>Array.IndexOf(tiles,tile);

    private bool CardReady(int index)

    {

        if(liveProgressionBoard!=null)return liveProgressionBoard.OfferUsable((OfferKind)offers[index]);

        if(progressionSnapshot?.offerUsable!=null)return progressionSnapshot.offerUsable[index];

        var offer=(OfferKind)offers[index];if(offer==OfferKind.HexBox||offer==OfferKind.RaiseHex)return true;if(BoardSimulation.IsShard(offer))return ShardUpgradeRules.ActiveTrait(BoardSimulation.ShardTrait(offer))&&earnedAffinities[BoardSimulation.ShardTrait(offer)]>=progression.shardUpgrades.ShardAffinity;var form=progression.Card(offer);return TowerProgressionSettings.IsPlayableCard(offer)&&(form==null||earnedAffinities[form.trait]>=form.affinityRequired);

    }

    private bool ValidTarget(HexTile tile)

    {

        int cell=CellFor(tile);if(cell<0)return false;
        var upgrade=progression.shardUpgrades.Offer((OfferKind)offers[selected]);
        if(upgrade!=null)
        {
            if(liveProgressionBoard!=null)return liveProgressionBoard.CanApplyOffer(selected,cell);
            return Occupied(cell)&&progression.shardUpgrades.Compatible(progression.Find(KindAt(cell)),progressionSnapshot?.upgradeStates?[cell],upgrade,earnedAffinities[upgrade.shardTraits[0]]);
        }
        if(offers[selected]!=ShopItem.RaiseHex&&!TowerProgressionSettings.IsPlayableCard((OfferKind)offers[selected]))return false;

        if(liveProgressionBoard!=null)return liveProgressionBoard.CanApplyOffer(selected,cell);

        var form=progression.Card((OfferKind)offers[selected]);

        if(form==null)return offers[selected]==ShopItem.RaiseHex?tile.CanRaise&&Mathf.Approximately(tile.SurfaceHeight,1):tile.TowerSlot!=null&&tile.TowerSlot.CanBuild;

        if(progressionSnapshot==null)return !form.evolution&&tile.TowerSlot!=null&&tile.TowerSlot.CanBuild;

        var snapshot=progressionSnapshot;

        if(earnedAffinities[form.trait]<form.affinityRequired)return false;

        return !snapshot.towers[cell]&&tile.TowerSlot!=null&&tile.TowerSlot.CanBuild;

    }

    private string TargetHint(HexTile tile)

    {

        var upgrade=progression.shardUpgrades.Offer((OfferKind)offers[selected]);
        if(upgrade!=null)return upgrade.name+" Â· "+upgrade.description+" Â· Click a compatible tower";
        var form=progression.Card((OfferKind)offers[selected]);

        return form==null?null:$"Build {form.name} Â· {form.price} gold";

    }

    private bool Occupied(int cell)=>liveProgressionBoard!=null?liveProgressionBoard.Towers[cell]:progressionSnapshot?.towers[cell]??false;

    private TowerKind KindAt(int cell)=>liveProgressionBoard!=null?liveProgressionBoard.TowerKinds[cell]:(TowerKind)(progressionSnapshot?.towerKinds[cell]??0);

    private int LevelAt(int cell)=>liveProgressionBoard!=null?liveProgressionBoard.TowerLevels[cell]:progressionSnapshot?.towerLevels[cell]??1;

    private int ShardsAt(int cell)=>liveProgressionBoard!=null?liveProgressionBoard.TowerShards[cell]:progressionSnapshot?.towerShards[cell]??0;

    private int TraitCount(int trait)

    {

        int count=0;for(int i=0;i<(tiles?.Length??0);i++)if(Occupied(i)&&TowerPresentation.Trait(KindAt(i))==trait)count++;return count;

    }

    private int TraitAffinity(int trait)

    {

        int total=0;for(int i=0;i<(tiles?.Length??0);i++)if(Occupied(i)&&TowerPresentation.Trait(KindAt(i))==trait)total++;return total;

    }

    private string CardTitle(int index)

    {

        if(offers[index]==ShopItem.HexBox)return "HEX LOOT BOX\n"+GetPrice(index)+" gold";

        var offer=(OfferKind)offers[index];var upgrade=progression.shardUpgrades.Offer(offer);if(upgrade!=null)return upgrade.name+"\n"+GetPrice(index)+" gold";if(BoardSimulation.IsShard(offer))return TowerPresentation.TraitName(BoardSimulation.ShardTrait(offer))+" Shard\n10 gold";if(offer==OfferKind.RaiseHex)return OpeningRaisesRemaining>0?"Starter Hex\nFREE":$"Raise Hex\n{GetPrice(index)} gold";

        var kind=TowerPresentation.Kind(offer,progression);var form=progression.Card(offer);

        return $"{TowerPresentation.Name(kind,progression)}\n"+(CardReady(index)?$"{GetPrice(index)} gold":$"{form.affinityRequired} Affinity to unlock");

    }

    private string CardDetails(int index)

    {

        var offer=(OfferKind)offers[index];
        var upgrade=progression.shardUpgrades.Offer(offer);
        if(upgrade!=null)return UpgradeDetails(upgrade);

        if(BoardSimulation.IsShard(offer))return "Collect 1 "+TowerPresentation.TraitName(BoardSimulation.ShardTrait(offer))+" shard. Click any compatible tower, select a shard, then choose one of three upgrades.";

        if(offer==OfferKind.HexBox)return "Hex loot box Â· "+GetPrice(index)+" gold\nAdds one box to your inventory. Open it to choose a map piece.";

        if(offer==OfferKind.RaiseHex)return $"Raise Hex Â· {GetPrice(index)} gold\n\nPlace one hex immediately on empty ground. Click a valid tile to buy and place; this piece never enters your inventory. The creature route must remain open.";

        var kind=TowerPresentation.Kind(offer,progression);var form=progression.Card(offer);

        string text=TowerPresentation.Details(kind,progression,price:GetPrice(index));

        

        if(form!=null)text+="\n\n"+EvolutionRequirements(form);

        if(sold[index])text+="\n\nSOLD â€” refresh to find more cards.";

        else if(Gold<GetPrice(index))text+=$"\n\nNeed {GetPrice(index)-Gold} more gold.";

        if(MazeEnabled)text+="\n\nSelect this tower, then click a valid raised hex to buy and place it immediately. Gold is charged only on successful placement.";

        return text;

    }

    private bool HasSource(TowerFormDefinition form)

    {

        for(int i=0;i<(tiles?.Length??0);i++)if(Occupied(i)&&KindAt(i)==form.sourceKind&&LevelAt(i)==form.sourceLevel&&ShardsAt(i)==0)return true;

        return false;

    }

    private string EvolutionRequirements(TowerFormDefinition form)

    {

        if(form==null)return "";

        int earned=earnedAffinities[form.trait];

        return $"{(earned>=form.affinityRequired?"Unlocked":"Locked")}: {form.affinityRequired} {TowerPresentation.TraitName(form.trait)} Affinity (earned {earned}).\nBuild on an empty raised hex. Each tower adds 1 Affinity to its trait. Buy a specific upgrade from the shop and apply it to a compatible tower.";

    }

    private readonly TraitWidgetShape[,] affinitySegments=new TraitWidgetShape[5,3];
    private int AffinityLevelStep=>Math.Max(1,progression.shardUpgrades.ShardAffinity);
    private static string TraitLevelNumeral(int level)
    {
        if(level<=0)return "0";
        if(level>3999)return level.ToString();
        var result=new System.Text.StringBuilder();
        int[] values={1000,900,500,400,100,90,50,40,10,9,5,4,1};
        string[] numerals={"M","CM","D","CD","C","XC","L","XL","X","IX","V","IV","I"};
        for(int i=0;i<values.Length;i++)while(level>=values[i]){result.Append(numerals[i]);level-=values[i];}
        return result.ToString();
    }
    private string TraitWidgetHint(int trait)
    {
        int affinity=earnedAffinities[trait],step=AffinityLevelStep;
        return $"{TowerPresentation.TraitName(trait)} - Level {TraitLevelNumeral(Math.Min(5,affinity/step+1))}\n{affinity} affinity - {affinity%step}/{step} toward next level\nClick to view unlocks";
    }
    private void BuildProgressionUI()
    {
        var rail=Panel("Traits",uiRoot.transform,Color.clear);rail.GetComponent<Image>().raycastTarget=false;
        Layout(rail,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(16,-125),new Vector2(180,125));
        for(int i=0;i<TowerStats.TraitCount;i++)
        {
            var item=Panel("Trait "+TowerPresentation.TraitName(i),rail,Color.clear);
            Layout(item,new Vector2(0,1),Vector2.one,new Vector2(0,-34-i*39),new Vector2(0,-i*39));
            var backing=Panel("Trait level backing",item,new Color(.045f,.055f,.025f,.38f));
            PlaytestUi.CleanShopSurface(backing.GetComponent<Image>());backing.GetComponent<Image>().raycastTarget=false;
            Layout(backing,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(-4,-17),new Vector2(70,17));
            var icon=Panel("Trait icon",item,Color.clear);icon.GetComponent<Image>().raycastTarget=false;
            Layout(icon,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(0,-16),new Vector2(32,16));
            var art=TowerPresentation.TraitIcon(i);
            if(art!=null)HudIcon.Portrait(icon,art,0);
            else HudIcon.Add(icon,(HudIconKind)((int)HudIconKind.Star+i),TowerPresentation.TraitColour(i),2);
            var badge=TraitWidgetShape.Add(item,"Level badge",true,Color.clear);
            Layout(badge.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(38,-13),new Vector2(68,13));
            affinityLabels[i]=Label("Level",badge.transform,20,TextAnchor.MiddleCenter);
            affinityLabels[i].color=new Color(1,.9f,.65f);affinityLabels[i].fontStyle=FontStyle.Normal;affinityLabels[i].raycastTarget=false;
            affinityLabels[i].resizeTextForBestFit=true;affinityLabels[i].resizeTextMinSize=10;affinityLabels[i].resizeTextMaxSize=20;
            Layout(affinityLabels[i].rectTransform,Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
            for(int segment=0;segment<3;segment++)
            {
                var bar=TraitWidgetShape.Add(item,"Progress "+segment,false,new Color(.055f,.065f,.025f,.65f));
                Layout(bar.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(77+segment*25,-5),new Vector2(99+segment*25,5));
                affinitySegments[i,segment]=bar;
            }
            int trait=i;item.gameObject.AddComponent<TowerHover>().Content=()=>TraitWidgetHint(trait);
            item.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenTree(trait));
            affinityEntries[i]=item.gameObject;
        }
        for(int i=0;i<affinityEntries.Length;i++)
        {
            if(affinityEntries[i]==null)continue;
            var caption=Label("Next milestone",affinityEntries[i].transform,11,TextAnchor.MiddleLeft);
            Layout(caption.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(77,-18),new Vector2(160,-5));
        }
        RefreshAffinityUI();
    }
    private void RefreshAffinityUI()
    {
        int visible=0,step=AffinityLevelStep;
        for(int i=0;i<affinityEntries.Length;i++)
        {
            if(affinityEntries[i]==null)continue;
            bool show=ShardUpgradeRules.ActiveTrait(i);affinityEntries[i].SetActive(show);if(!show)continue;
            var rect=(RectTransform)affinityEntries[i].transform;
            rect.offsetMin=new Vector2(0,-34-visible*39);rect.offsetMax=new Vector2(0,-visible*39);visible++;
            int affinity=earnedAffinities[i],filled=(int)((long)(affinity%step)*3/step);
            ObserveAffinityAnimation(i,affinity);
            affinityLabels[i].text=affinity.ToString();
            var next=progression.forms.Where(f=>f.trait==i&&f.affinityRequired>affinity).OrderBy(f=>f.affinityRequired).FirstOrDefault();
            var caption=affinityEntries[i].transform.Find("Next milestone")?.GetComponent<Text>();
            if(caption!=null)caption.text=next==null?"All unlocked":affinity+" / "+next.affinityRequired+" next";
            for(int segment=0;segment<3;segment++)
                affinitySegments[i,segment].color=segment<filled?TowerPresentation.TraitColour(i):new Color(.055f,.065f,.025f,.65f);
        }
    }

    private readonly System.Collections.Generic.List<(int affinity,Text label)> traitMilestones=new System.Collections.Generic.List<(int,Text)>();
    public void OpenTree(int trait=0)
    {
        if(HexPlacementRequired)return;
        CancelPlacement();HideTraitTowerHover();treeTrait=Mathf.Clamp(trait,0,TowerStats.TraitCount-1);
        if(treePanel!=null)Destroy(treePanel);
        treeNodes.Clear();traitMilestones.Clear();
        var panel=HoverFrame("Trait progression",uiRoot.transform);treePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-450,-370),new Vector2(450,370));
        var canvas=(RectTransform)uiRoot.transform;
        panel.localScale=Vector3.one*Mathf.Min(1,(canvas.rect.width-32)/900,(canvas.rect.height-32)/740);
        // The frame receives pointer hits so clicks inside the window never place board objects.
        panel.GetComponent<TowerBuyFrame>().raycastTarget=true;
        var banner=Panel("Trait banner",panel,Color.clear);banner.GetComponent<Image>().raycastTarget=false;
        Layout(banner,new Vector2(0,1),new Vector2(0,1),new Vector2(26,-112),new Vector2(116,-16));
        var art=TowerPresentation.TraitIcon(treeTrait);
        if(art!=null)HudIcon.Portrait(banner,art,0);
        else HudIcon.Add(banner,(HudIconKind)((int)HudIconKind.Star+treeTrait),TowerPresentation.TraitColour(treeTrait),4);
        treeText=Label("Trait title",panel,32,TextAnchor.MiddleLeft);treeText.fontStyle=FontStyle.Bold;
        Layout(treeText.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(140,-65),new Vector2(-90,-15));
        var identity=Label("Trait identity",panel,17,TextAnchor.MiddleLeft);
        identity.text=treeTrait==0?"Support, cooperation and overlapping auras.":treeTrait==1?"Fast attacks, critical hits and sustained pressure.":treeTrait==2?"Charged magic, focused damage and enchantments for any attacking trait.":treeTrait==3?"Burst with stored seeds, then regrow shots. Only targets enemies without that tower's poison or slow.":"Heavy attacks, area damage and overheating.";
        Layout(identity.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(140,-106),new Vector2(-70,-62));
        var close=HoverFrame("Close trait window",panel);close.GetComponent<TowerBuyFrame>().raycastTarget=true;
        Layout(close,new Vector2(1,1),Vector2.one,new Vector2(-66,-64),new Vector2(-20,-18));
        close.gameObject.AddComponent<Button>().onClick.AddListener(()=>{HideTraitTowerHover();treePanel.SetActive(false);});
        var x=Label("Close",close,28,TextAnchor.MiddleCenter);x.text="X";Layout(x.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var viewport=Panel("Milestone viewport",panel,new Color(.025f,.03f,.05f,.1f));
        Layout(viewport,Vector2.zero,Vector2.one,new Vector2(20,22),new Vector2(-20,-164));
        viewport.gameObject.AddComponent<RectMask2D>();
        var content=Panel("Milestones",viewport,Color.clear);treeBody=content;content.GetComponent<Image>().raycastTarget=false;
        content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.offsetMin=new Vector2(0,-1100);content.offsetMax=Vector2.zero;
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
        var forms=progression.forms.Where(f=>f.trait==treeTrait&&TowerProgressionSettings.IsPlayableCard(f.card)).OrderBy(f=>f.tier).ToArray();
        var rules=progression.shardUpgrades;
        int[] thresholds={0,rules.secondTowerAffinity,rules.thirdTowerAffinity,rules.upgradeAffinity[2],rules.upgradeAffinity[3]};
        for(int row=0;row<5;row++)
        {
            var band=Panel("Milestone "+row,content,Color.clear);band.GetComponent<Image>().raycastTarget=false;
            Layout(band,new Vector2(0,1),Vector2.one,new Vector2(0,-220*(row+1)),new Vector2(0,-220*row));
            var divider=Panel("Separator",band,new Color(.45f,.39f,.35f,.7f));divider.GetComponent<Image>().raycastTarget=false;
            Layout(divider,Vector2.zero,new Vector2(1,0),new Vector2(5,0),new Vector2(-5,1));
            var badge=TraitWidgetShape.Add(band,"Milestone badge",true,TowerPresentation.TraitColour(treeTrait)*.65f);
            Layout(badge.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(28,-95),new Vector2(96,-20));
            var numeral=Label("Stage",badge.transform,30,TextAnchor.MiddleCenter);numeral.text=TraitLevelNumeral(row);
            Layout(numeral.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var requirement=Label("Affinity required",band,16,TextAnchor.MiddleCenter);
            Layout(requirement.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(5,-151),new Vector2(123,-102));
            traitMilestones.Add((thresholds[row],requirement));
            var portrait=HoverFrame("Milestone portrait",band);portrait.GetComponent<TowerBuyFrame>().raycastTarget=true;
            Layout(portrait,new Vector2(0,1),new Vector2(0,1),new Vector2(140,-160),new Vector2(270,-12));
            var f=row<forms.Length?forms[row]:null;
            var image=HudIcon.Portrait(portrait,f!=null?TowerPresentation.Icon(f.card):TowerPresentation.TraitIcon(treeTrait),5);
            Layout(image.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,28),new Vector2(-6,-6));
            var name=Label("Tower name",portrait,15,TextAnchor.MiddleCenter);
            name.text=f?.name??(row==3?"Special Upgrades":"Legendary Upgrades");
            Layout(name.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(5,4),new Vector2(-5,35));
            if(f!=null)
            {
                treeNodes.Add((f.kind,image,null));
                var towerOffer=f.card;var hover=portrait.gameObject.AddComponent<TowerHover>();hover.CustomPopup=true;
                hover.HoverStarted=()=>ShowTraitTowerHover(towerOffer);hover.HoverEnded=HideTraitTowerHover;
            }
            float unlockLeft=JournalUnitAtMilestone(band,thresholds[row])?418:294;
            var heading=Label("Unlocks",band,19,TextAnchor.MiddleLeft);heading.fontStyle=FontStyle.Bold;
            heading.text=row==0?"First tower":"Unlocked buffs";
            Layout(heading.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(unlockLeft,-43),new Vector2(-12,-10));
            if(row==0)
            {
                var summary=Label("How to progress",band,17,TextAnchor.UpperLeft);
                summary.text=(f?.description??"")+"\n\nBuy towers to build affinity. Hover a tower portrait for stats and abilities.";
                Layout(summary.rectTransform,Vector2.zero,Vector2.one,new Vector2(unlockLeft,23),new Vector2(-20,-54));
            }
            else
            {
                var tier=row==1?UpgradeTier.Basic:row==2?UpgradeTier.Advanced:row==3?UpgradeTier.Special:UpgradeTier.Mastery;
                var upgrades=rules.definitions.Where(d=>d.functional&&d.tier==tier&&d.shardTraits.Contains(treeTrait)).ToArray();
                for(int u=0;u<upgrades.Length;u++)
                {
                    var d=upgrades[u];int col=u%6,line=u/6;
                    var chip=HoverFrame("Upgrade "+d.id,band);chip.GetComponent<TowerBuyFrame>().raycastTarget=true;
                    Layout(chip,new Vector2(0,1),new Vector2(0,1),new Vector2(unlockLeft+col*69,-136-line*78),new Vector2(unlockLeft+col*69+63,-60-line*78));
                    var glyph=TowerPresentation.UpgradeGraphic(chip,d,TowerPresentation.TraitColour(treeTrait),0,d.modifiers.Length>0?UpgradeGlyph(d.modifiers[0].stat):HudIconKind.Crystal);
                    Layout(glyph.rectTransform,Vector2.zero,Vector2.one,new Vector2(2,29),new Vector2(-2,-2));
                    var buffName=Label("Buff name",chip,11,TextAnchor.MiddleCenter);buffName.text=d.name;buffName.horizontalOverflow=HorizontalWrapMode.Wrap;
                    Layout(buffName.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(2,2),new Vector2(-2,29));
                    chip.gameObject.AddComponent<TowerHover>().Upgrade=d;
                }
            }
        }
        treeLegend=Label("Progression hint",panel,14,TextAnchor.MiddleCenter);
        treeLegend.text="Scroll for all milestones - Hover portraits for details - Gold buys towers and upgrades; affinity unlocks offers";
        Layout(treeLegend.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(22,12),new Vector2(-22,43));
        UpdateTree();
        ExtendJournal(panel);
    }

    private void UpdateTree()

    {

        if(treeText==null)return;

        treeText.text=menuJournalMode?"TOWER JOURNAL · "+TowerPresentation.TraitName(treeTrait):$"{TowerPresentation.TraitName(treeTrait)} - {earnedAffinities[treeTrait]} affinity";
        foreach(var milestone in traitMilestones){bool unlocked=earnedAffinities[treeTrait]>=milestone.affinity;milestone.label.text=$"Affinity {milestone.affinity}\n{(unlocked?"Unlocked":"Locked")}";milestone.label.color=unlocked?new Color(1,.9f,.65f):new Color(.6f,.59f,.57f);}

        foreach(var node in treeNodes)

        {

            var form=progression.Find(node.kind);bool unlocked=menuJournalMode||form==null||earnedAffinities[form.trait]>=form.affinityRequired;

            if(node.icon!=null){node.icon.material=unlocked?null:GreyMaterial;node.icon.color=unlocked?Color.white:new Color(.55f,.55f,.55f);}

            if(node.locked!=null)node.locked.SetActive(!unlocked);

        }

    }

    private Material greyMaterial;

    private Material GreyMaterial

    {

        get{if(greyMaterial==null){var shader=Shader.Find("UI/TowerGreyscale");if(shader!=null)greyMaterial=new Material(shader);}return greyMaterial;}

    }

}

