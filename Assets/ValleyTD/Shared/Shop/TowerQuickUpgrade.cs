using System.Linq;

using UnityEngine;

using UnityEngine.UI;

using ValleyTD.Match;



public sealed partial class TowerShop

{

    private GameObject quickUpgradePanel;

    private Text quickUpgradeText;

    private RectTransform upgradeBody;

    private int quickUpgradeCell=-1,renderedUpgradeRevision=-2;

    private float upgradePendingUntil;

    private int movingPlacedCell=-1;

    private ShardUpgradeSelection CurrentUpgradeSelection=>liveProgressionBoard!=null?liveProgressionBoard.UpgradeSelection:progressionSnapshot?.upgradeSelection;

    private int ShardBalance(int trait)=>liveProgressionBoard?.TraitShards[trait]??progressionSnapshot?.traitShards?[trait]??0;

    private void BuildQuickUpgrade()

    {

        var panel=Panel("Shard Upgrade",uiRoot.transform,new Color(.035f,.045f,.06f,.99f));quickUpgradePanel=panel.gameObject;

        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-410,-215),new Vector2(410,215));

        quickUpgradeText=Label("Upgrade Details",panel,19,TextAnchor.MiddleCenter);

        Layout(quickUpgradeText.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(20,-86),new Vector2(-20,-12));

        upgradeBody=Panel("Upgrade cards",panel,Color.clear);

        Layout(upgradeBody,Vector2.zero,Vector2.one,new Vector2(20,105),new Vector2(-20,-100));

        var close=Panel("Close Upgrade",panel,new Color(.2f,.15f,.1f));

        Layout(close,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-75,14),new Vector2(75,52));

        close.gameObject.AddComponent<Button>().onClick.AddListener(()=>quickUpgradePanel.SetActive(false));

        var label=Label("Close",close,14,TextAnchor.MiddleCenter);label.text="Close";

        Layout(label.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);

        var move=Panel("Move object",panel,new Color(.15f,.2f,.19f));Layout(move,new Vector2(0,0),new Vector2(.5f,0),new Vector2(20,60),new Vector2(-5,96));

        move.gameObject.AddComponent<Button>().onClick.AddListener(()=>{movingPlacedCell=quickUpgradeCell;quickUpgradePanel.SetActive(false);statusLabel.text="Move for free: click a valid destination. Right-click / Esc cancels.";});

        var moveLabel=Label("Move",move,14,TextAnchor.MiddleCenter);moveLabel.text="Move - Free";Layout(moveLabel.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);

        var remove=Panel("Destroy object",panel,new Color(.25f,.12f,.1f));Layout(remove,new Vector2(.5f,0),new Vector2(1,0),new Vector2(5,60),new Vector2(-20,96));

        remove.gameObject.AddComponent<Button>().onClick.AddListener(()=>{

            if(!match.LocalCanBuild)return;var tile=tiles[quickUpgradeCell];

            bool accepted=match.Command(new PlayerCommand{kind=Occupied(quickUpgradeCell)?CommandKind.DestroyTower:CommandKind.DestroyHex,x=tile.GridPosition.x,y=tile.GridPosition.y});
            PlayInteractionSound(accepted ? "Remove" : "Deny");
            if(accepted)quickUpgradePanel.SetActive(false);

        });

        var removeLabel=Label("Remove",remove,14,TextAnchor.MiddleCenter);removeLabel.text="Destroy - Free";Layout(removeLabel.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);

        renderedUpgradeRevision=-2;quickUpgradePanel.SetActive(false);

    }

    public bool OpenQuickUpgrade(HexTile tile)

    {

        if(tile==null||IsSpectating||HexPlacementRequired||match==null)return false;

        int cell=CellFor(tile);if(cell<0||!Occupied(cell)&&tile.SurfaceHeight<=1.01f)return false;

        CancelPlacement();quickUpgradeCell=CurrentUpgradeSelection?.cell??cell;

        if(quickUpgradePanel!=null)Destroy(quickUpgradePanel);

        BuildQuickUpgrade();quickUpgradePanel.SetActive(true);RefreshQuickUpgrade();return true;

    }

    private void BeginUpgrade(int trait)

    {

        if(match==null||!match.LocalCanBuild||Time.unscaledTime<upgradePendingUntil)return;

        var tile=tiles[quickUpgradeCell];

        if(match.Command(new PlayerCommand{kind=CommandKind.BeginShardUpgrade,offer=trait,x=tile.GridPosition.x,y=tile.GridPosition.y}))upgradePendingUntil=Time.unscaledTime+.2f;

        RefreshQuickUpgrade();

    }

    public bool TryQuickUpgrade()=>TryQuickUpgrade(0);

    public bool TryQuickUpgrade(int upgrade)

    {

        var selection=CurrentUpgradeSelection;

        if(IsSpectating||match==null||!match.LocalCanBuild||selection==null||quickUpgradeCell!=selection.cell||Time.unscaledTime<upgradePendingUntil)return false;

        var tile=tiles[selection.cell];

        bool accepted=match.Command(new PlayerCommand{kind=CommandKind.ChooseShardUpgrade,offer=upgrade,count=selection.revision,x=tile.GridPosition.x,y=tile.GridPosition.y});
        PlayInteractionSound(accepted ? "Upgrade" : "Deny");

        if(accepted){upgradePendingUntil=Time.unscaledTime+.2f;quickUpgradePanel.SetActive(false);}

        return accepted;

    }

    private void RefreshQuickUpgrade()

    {

        if(quickUpgradePanel==null||!quickUpgradePanel.activeSelf)return;

        if(IsSpectating||quickUpgradeCell<0||!Occupied(quickUpgradeCell)&&tiles[quickUpgradeCell].SurfaceHeight<=1.01f){quickUpgradePanel.SetActive(false);return;}

        var selection=CurrentUpgradeSelection;var form=progression.Find(KindAt(quickUpgradeCell));if(!Occupied(quickUpgradeCell)||form==null)

        {

            quickUpgradeText.text="Raised Hex\nMove or destroy for free.";

            upgradeBody.gameObject.SetActive(false);return;

        }

        var state=liveProgressionBoard?.UpgradeStates[quickUpgradeCell]??progressionSnapshot?.upgradeStates?[quickUpgradeCell];
        var rules=progression.shardUpgrades;
        quickUpgradeText.text=$"{form.name} · {rules.UsedSlots(state)}/{rules.Capacity(state)} slots\nBuy upgrades directly from the shop.";
        upgradeBody.gameObject.SetActive(true);
        int revision=state?.applied.Length??0;if(renderedUpgradeRevision==revision)return;renderedUpgradeRevision=revision;
        foreach(Transform child in upgradeBody)Destroy(child.gameObject);
        var applied=state?.applied??System.Array.Empty<string>();
        for(int i=0;i<applied.Length;i++)
        {
            var d=rules.definitions.FirstOrDefault(x=>x.id==applied[i]);if(d==null)continue;
            var chip=Panel(d.name,upgradeBody,new Color(.12f,.1f,.08f));
            Layout(chip,new Vector2(0,1),new Vector2(0,1),new Vector2(10+i%6*90,-90-i/6*90),new Vector2(90+i%6*90,-10-i/6*90));
            var icon=TowerPresentation.UpgradeGraphic(chip,d,TowerPresentation.TraitColour(d.shardTraits[0]),12,HudIconKind.Crystal);
            chip.gameObject.AddComponent<TowerHover>().Content=()=>d.name+"\n"+d.description;
        }
    }
    private static HudIconKind UpgradeGlyph(UpgradeStat stat)=>stat==UpgradeStat.SpellEcho?HudIconKind.Refresh:stat==UpgradeStat.ArcaneFocus?HudIconKind.Attack:stat==UpgradeStat.RunicInscription?HudIconKind.Portal:stat==UpgradeStat.UnstableEnergy?HudIconKind.Star:stat==UpgradeStat.ArcaneCorruption?HudIconKind.Mushroom:stat==UpgradeStat.SpellResonance||stat==UpgradeStat.ArcaneInfusion?HudIconKind.Crystal:stat==UpgradeStat.AttackSpeed||stat==UpgradeStat.ResourceRecovery||stat==UpgradeStat.TickRate?HudIconKind.Refresh:stat==UpgradeStat.Range||stat==UpgradeStat.AuraRadius||stat==UpgradeStat.AreaRadius?HudIconKind.Hexagon:stat==UpgradeStat.ResourceCapacity||stat==UpgradeStat.ResourceEfficiency?HudIconKind.Bag:stat==UpgradeStat.EffectDuration||stat==UpgradeStat.EffectStrength?HudIconKind.Mushroom:HudIconKind.Attack;

    private bool UIEligible(ShardUpgradeDefinition d,int trait,TowerFormDefinition form,TowerUpgradeState state)

    {

        if(liveProgressionBoard!=null)return liveProgressionBoard.EligibleUpgrade(quickUpgradeCell,trait,d);

        var rules=progression.shardUpgrades;var history=state?.applied??System.Array.Empty<string>();

        return d.shardTraits.Contains(trait)&&(ShardUpgradeRules.Capabilities(form)&d.required)==d.required&&earnedAffinities[trait]>=rules.upgradeAffinity[(int)d.tier]&&(!rules.requireTargetAffinity||earnedAffinities[form.trait]>=rules.upgradeAffinity[(int)d.tier])&&(rules.maxUpgradesPerTower==0||history.Length<rules.maxUpgradesPerTower)&&(d.maxStacks==0||history.Count(id=>id==d.id)<d.maxStacks);

    }

}

