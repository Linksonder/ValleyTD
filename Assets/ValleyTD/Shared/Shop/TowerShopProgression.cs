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
    private int CellFor(HexTile tile)=>Array.IndexOf(tiles,tile);
    private bool CardReady(int index)
    {
        if(liveProgressionBoard!=null)return liveProgressionBoard.OfferUsable((OfferKind)offers[index]);
        if(progressionSnapshot?.offerUsable!=null)return progressionSnapshot.offerUsable[index];
        var offer=(OfferKind)offers[index];if(offer==OfferKind.HexBox||offer==OfferKind.RaiseHex)return true;if(BoardSimulation.IsShard(offer))return earnedAffinities[BoardSimulation.ShardTrait(offer)]>=10;var form=progression.Card(offer);return TowerProgressionSettings.IsPlayableCard(offer)&&(form==null||earnedAffinities[form.trait]>=form.affinityRequired);
    }
    private bool ValidTarget(HexTile tile)
    {
        int cell=CellFor(tile);if(cell<0||offers[selected]!=ShopItem.RaiseHex&&!TowerProgressionSettings.IsPlayableCard((OfferKind)offers[selected]))return false;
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
        var form=progression.Card((OfferKind)offers[selected]);
        return form==null?null:$"Build {form.name} · {form.price} gold";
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
        int total=0;for(int i=0;i<(tiles?.Length??0);i++)if(Occupied(i)&&TowerPresentation.Trait(KindAt(i))==trait)total+=LevelAt(i);return total;
    }
    private string CardTitle(int index)
    {
        if(offers[index]==ShopItem.HexBox)return "HEX LOOT BOX\n"+GetPrice(index)+" gold";
        var offer=(OfferKind)offers[index];if(BoardSimulation.IsShard(offer))return TowerPresentation.TraitName(BoardSimulation.ShardTrait(offer))+" Shard\n10 gold";if(offer==OfferKind.RaiseHex)return OpeningRaisesRemaining>0?"Starter Hex\nFREE":$"Raise Hex\n{GetPrice(index)} gold";
        var kind=TowerPresentation.Kind(offer,progression);var form=progression.Card(offer);
        return $"{TowerPresentation.Name(kind,progression)}\n"+(CardReady(index)?$"{GetPrice(index)} gold":$"{form.affinityRequired} Affinity to unlock");
    }
    private string CardDetails(int index)
    {
        var offer=(OfferKind)offers[index];
        if(BoardSimulation.IsShard(offer))return "Collect 1 "+TowerPresentation.TraitName(BoardSimulation.ShardTrait(offer))+" shard. Click a tower of this trait to spend shards on upgrades.";
        if(offer==OfferKind.HexBox)return "Hex loot box · "+GetPrice(index)+" gold\nAdds one box to your inventory. Open it to choose a map piece.";
        if(offer==OfferKind.RaiseHex)return $"Raise Hex · {GetPrice(index)} gold\n\nPlace one hex immediately on empty ground. Click a valid tile to buy and place; this piece never enters your inventory. The creature route must remain open.";
        var kind=TowerPresentation.Kind(offer,progression);var form=progression.Card(offer);
        string text=TowerPresentation.Details(kind,progression,price:GetPrice(index));
        
        if(form!=null)text+="\n\n"+EvolutionRequirements(form);
        if(sold[index])text+="\n\nSOLD — refresh to find more cards.";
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
        return $"{(earned>=form.affinityRequired?"Unlocked":"Locked")}: {form.affinityRequired} {TowerPresentation.TraitName(form.trait)} Affinity (earned {earned}).\nBuild on an empty raised hex. Each tower adds 1 Affinity to its trait. Spend matching trait shards to upgrade towers.";
    }
    private void BuildProgressionUI()
    {
        var rail=Panel("Base Traits",uiRoot.transform,Color.clear);rail.GetComponent<Image>().raycastTarget=false;
        Layout(rail,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(16,-65),new Vector2(68,205));
        for(int i=0;i<TowerStats.TraitCount;i++)
        {
            var item=Panel("Trait "+TowerPresentation.TraitName(i),rail,new Color(.055f,.085f,.13f,.97f));
            Layout(item,new Vector2(0,1),Vector2.one,new Vector2(0,-42-i*46),new Vector2(0,-i*46));
            affinityLabels[i]=Label("Trait",item,14,TextAnchor.MiddleLeft);affinityLabels[i].color=TowerPresentation.TraitColour(i);
            Layout(affinityLabels[i].rectTransform,Vector2.zero,Vector2.one,new Vector2(12,2),new Vector2(-6,-2));
            var traitArt=TowerPresentation.TraitIcon(i);
            if(traitArt!=null)
            {
                // Keep supplied artwork colours: gold star on dark blue, charcoal paw on red.
                item.GetComponent<Image>().color=i==0?new Color(.09f,.16f,.3f):TowerPresentation.TraitColour(i);
                HudIcon.Portrait(item,traitArt,2);affinityLabels[i].color=Color.white;
            }
            else HudIcon.Add(item,(HudIconKind)((int)HudIconKind.Star+i),TowerPresentation.TraitColour(i),5);
            affinityLabels[i].alignment=TextAnchor.LowerRight;affinityLabels[i].fontSize=11;affinityLabels[i].transform.SetAsLastSibling();
            int index=i;item.gameObject.AddComponent<TowerHover>().Content=()=>TowerPresentation.TraitName(index)+"\n"+earnedAffinities[index]+" affinity · "+ShardBalance(index)+" shards\nClick to view the tower web";
            affinityEntries[i]=item.gameObject;
            int trait=i;item.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenTree(trait));
        }
        RefreshAffinityUI();
        }
    private void RefreshAffinityUI()
    {
        int visible=0;
        for(int i=0;i<5;i++)
        {
            if(affinityEntries[i]==null)continue;bool show=i<TowerStats.TraitCount;affinityEntries[i].SetActive(show);if(!show)continue;
            var rect=(RectTransform)affinityEntries[i].transform;rect.offsetMin=new Vector2(0,-42-visible*46);rect.offsetMax=new Vector2(0,-visible*46);visible++;
            affinityLabels[i].text=earnedAffinities[i].ToString();
        }
    }
    public void OpenTree(int trait=0)
    {
        if(HexPlacementRequired)return;
        CancelPlacement();treeTrait=Mathf.Clamp(trait,0,TowerStats.TraitCount-1);
        if(treePanel!=null)Destroy(treePanel);
        treeNodes.Clear();
        var panel=Panel("Trait Web",uiRoot.transform,new Color(.035f,.055f,.09f,.99f));treePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-350,-190),new Vector2(350,190));
        treeText=Label("Affinity",panel,20,TextAnchor.MiddleCenter);Layout(treeText.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(12,-52),new Vector2(-65,-8));
        var close=Panel("Close web",panel,new Color(.2f,.25f,.32f));Layout(close,new Vector2(1,1),Vector2.one,new Vector2(-58,-44),new Vector2(-10,-10));
        close.gameObject.AddComponent<Button>().onClick.AddListener(()=>treePanel.SetActive(false));var x=Label("Close",close,14,TextAnchor.MiddleCenter);x.text="Close";Layout(x.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var body=Panel("Tower choices",panel,Color.clear);treeBody=body;Layout(body,Vector2.zero,Vector2.one,new Vector2(20,95),new Vector2(-20,-75));body.GetComponent<Image>().raycastTarget=false;
        var forms=progression.forms.Where(f=>f.trait==treeTrait&&TowerProgressionSettings.IsPlayableCard(f.card)).OrderBy(f=>f.affinityRequired).ToArray();
        for(int i=0;i<forms.Length;i++)
        {
            var f=forms[i];float px=forms.Length==1?.5f:.18f+i*.32f;
            AddTreeNode(f.kind,new Vector2(px,.55f));
            var requirement=Label("Unlock "+f.id,body,15,TextAnchor.MiddleCenter);requirement.text=f.affinityRequired==0?"Available from start":$"{f.affinityRequired} Affinity";
            Layout(requirement.rectTransform,new Vector2(px,0),new Vector2(px,0),new Vector2(-90,-24),new Vector2(90,6));
        }
        treeLegend=Label("How Affinity works",panel,15,TextAnchor.MiddleCenter);treeLegend.text="Each tower adds 1 Affinity to its trait. Unlocks stay earned.\nBuy each unlocked tower separately. Click towers to buy upgrades with matching trait shards.";
        Layout(treeLegend.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(16,12),new Vector2(-16,76));
        UpdateTree();
    }
    private void AddTreeNode(TowerKind kind,Vector2 position)
    {
        var node=Panel("Node "+kind,treeBody,new Color(.12f,.18f,.27f));Layout(node,position,position,new Vector2(-72,-55),new Vector2(72,55));
        var portrait=Panel("Portrait",node,Color.white);Layout(portrait,new Vector2(0,.22f),Vector2.one,new Vector2(3,0),new Vector2(-3,-3));var image=portrait.GetComponent<Image>();image.sprite=TowerPresentation.Icon(TowerPresentation.Card(kind,progression));image.preserveAspect=true;image.raycastTarget=false;
        var name=Label("Name",node,15,TextAnchor.MiddleCenter);name.text=TowerPresentation.Name(kind,progression);Layout(name.rectTransform,Vector2.zero,new Vector2(1,.22f),new Vector2(3,0),new Vector2(-3,0));
        node.gameObject.AddComponent<TowerHover>().Content=()=>TowerPresentation.Details(kind,progression,price:progression.Find(kind)?.price??arrowTowerPrice)+(progression.Find(kind)?.evolution==true?"\n\n"+EvolutionRequirements(progression.Find(kind)):"\n\nBuild on an empty raised hex.");
        treeNodes.Add((kind,image,null));
    }
    private void AddRelationship(TowerKind target,Vector2 end)
    {
        var go=new GameObject("Relationship "+target,typeof(RectTransform),typeof(TowerTreeLine));go.transform.SetParent(treeBody,false);var line=go.GetComponent<TowerTreeLine>();Layout((RectTransform)go.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);line.From=new Vector2(.53f,.72f);line.To=end;line.color=new Color(.35f,.46f,.6f);
        var position=(line.From+end)*.5f;var badge=Panel("Requirement "+target,treeBody,new Color(.09f,.13f,.2f));Layout(badge,position,position,new Vector2(-16,-16),new Vector2(16,16));
        // A native UI padlock: shackle, hollow centre and solid body.
        var shackle=Panel("Shackle",badge,new Color(1,.77f,.35f));Layout(shackle,new Vector2(.28f,.43f),new Vector2(.72f,.85f),Vector2.zero,Vector2.zero);
        var hole=Panel("Shackle Hole",shackle,new Color(.09f,.13f,.2f));Layout(hole,new Vector2(.23f,0),new Vector2(.77f,.76f),Vector2.zero,Vector2.zero);
        var body=Panel("Lock Body",badge,new Color(1,.77f,.35f));Layout(body,new Vector2(.18f,.17f),new Vector2(.82f,.56f),Vector2.zero,Vector2.zero);
        foreach(var graphic in badge.GetComponentsInChildren<Image>())graphic.raycastTarget=false;badge.GetComponent<Image>().raycastTarget=true;
        badge.gameObject.AddComponent<TowerHover>().Content=()=>EvolutionRequirements(progression.Find(target));treeNodes.Add((target,null,badge.gameObject));
    }
    private void UpdateTree()
    {
        if(treeText==null)return;
        treeText.text=$"{TowerPresentation.TraitName(treeTrait)} · {earnedAffinities[treeTrait]} AFFINITY";
        foreach(var node in treeNodes)
        {
            var form=progression.Find(node.kind);bool unlocked=form==null||earnedAffinities[form.trait]>=form.affinityRequired;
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
