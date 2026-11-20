using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public sealed partial class TowerShop
{
    private GameObject quickUpgradePanel;
    private Text quickUpgradeText,quickUpgradeCaption;
    private Button quickUpgradeButton;
    private int quickUpgradeCell=-1;
    private float upgradePendingUntil;
    private void BuildQuickUpgrade()
    {
        var panel=Panel("Quick Upgrade",uiRoot.transform,new Color(.045f,.06f,.08f,.98f));quickUpgradePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-225,260),new Vector2(225,410));
        quickUpgradeText=Label("Upgrade Details",panel,16,TextAnchor.MiddleCenter);Layout(quickUpgradeText.rectTransform,Vector2.zero,Vector2.one,new Vector2(12,58),new Vector2(-12,-10));
        var action=Panel("Upgrade Tower",panel,new Color(.3f,.22f,.10f));Layout(action,Vector2.zero,new Vector2(1,0),new Vector2(14,12),new Vector2(-100,52));
        quickUpgradeButton=action.gameObject.AddComponent<Button>();quickUpgradeButton.onClick.AddListener(()=>TryQuickUpgrade());
        quickUpgradeCaption=Label("Upgrade Action",action,17,TextAnchor.MiddleCenter);Layout(quickUpgradeCaption.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var close=Panel("Close Upgrade",panel,new Color(.13f,.16f,.18f));Layout(close,new Vector2(1,0),new Vector2(1,0),new Vector2(-90,12),new Vector2(-14,52));
        close.gameObject.AddComponent<Button>().onClick.AddListener(()=>quickUpgradePanel.SetActive(false));var label=Label("Close",close,14,TextAnchor.MiddleCenter);label.text="Close";Layout(label.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        quickUpgradePanel.SetActive(false);
    }
    private int ShardBalance(int trait)=>liveProgressionBoard?.TraitShards[trait]??progressionSnapshot?.traitShards?[trait]??0;
    private int QuickUpgradePrice()=>quickUpgradeCell>=0&&Occupied(quickUpgradeCell)?LevelAt(quickUpgradeCell):-1;
    public bool OpenQuickUpgrade(HexTile tile)
    {
        if(tile==null||IsSpectating||HexPlacementRequired||match==null)return false;
        int cell=CellFor(tile);if(cell<0||!Occupied(cell))return false;
        CancelPlacement();quickUpgradeCell=cell;
        if(quickUpgradePanel!=null)Destroy(quickUpgradePanel);
        BuildQuickUpgrade();
        var choices=progression.Find(KindAt(cell))?.upgrades;
        if(choices==null||choices.Length==0)return false;
        quickUpgradeButton.gameObject.SetActive(false);
        for(int i=0;i<choices.Length;i++)
        {
            int choice=i;var definition=choices[i];
            var row=Panel("Upgrade "+i,quickUpgradePanel.transform,new Color(.3f,.22f,.1f));
            Layout(row,Vector2.zero,new Vector2(1,0),new Vector2(14,12+i*44),new Vector2(-100,52+i*44));
            row.gameObject.AddComponent<Button>().onClick.AddListener(()=>TryQuickUpgrade(choice));
            var text=Label("Upgrade",row,14,TextAnchor.MiddleCenter);
            text.text=$"{definition.name}: DMG +{definition.damageBonus:P0}, speed +{definition.attackSpeedBonus:P0}";
            Layout(text.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        }
        Layout(quickUpgradeText.rectTransform,Vector2.zero,Vector2.one,new Vector2(12,20+choices.Length*44),new Vector2(-12,-10));
        ((RectTransform)quickUpgradePanel.transform).sizeDelta=new Vector2(560,110+choices.Length*44);
        quickUpgradePanel.SetActive(true);RefreshQuickUpgrade();return true;
    }
    public bool TryQuickUpgrade()=>TryQuickUpgrade(0);
    public bool TryQuickUpgrade(int upgrade)
    {
        if(IsSpectating||match==null||!match.LocalCanBuild||quickUpgradeCell<0||Time.unscaledTime<upgradePendingUntil)return false;
        int price=QuickUpgradePrice();var form=progression.Find(KindAt(quickUpgradeCell));
        if(price<0||form==null||ShardBalance(form.trait)<price)return false;
        var tile=tiles[quickUpgradeCell];
        bool accepted=match.Command(new PlayerCommand{kind=CommandKind.Upgrade,offer=upgrade,x=tile.GridPosition.x,y=tile.GridPosition.y});
        if(accepted)upgradePendingUntil=Time.unscaledTime+.2f;
        RefreshQuickUpgrade();return accepted;
    }
    private void RefreshQuickUpgrade()
    {
        if(quickUpgradePanel==null||!quickUpgradePanel.activeSelf)return;
        if(IsSpectating||quickUpgradeCell<0||!Occupied(quickUpgradeCell)){quickUpgradePanel.SetActive(false);return;}
        var form=progression.Find(KindAt(quickUpgradeCell));if(form==null)return;
        int balance=ShardBalance(form.trait),cost=QuickUpgradePrice();
        quickUpgradeText.text=$"{form.name} - Level {LevelAt(quickUpgradeCell)}\n{balance} {TowerPresentation.TraitName(form.trait)} shards - Upgrade costs {cost} shards";
        foreach(var button in quickUpgradePanel.GetComponentsInChildren<Button>())
            if(button!=quickUpgradeButton&&button.gameObject.name.StartsWith("Upgrade "))button.interactable=balance>=cost&&match.LocalCanBuild&&Time.unscaledTime>=upgradePendingUntil;
    }
}
