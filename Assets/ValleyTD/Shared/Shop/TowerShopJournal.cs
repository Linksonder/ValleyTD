using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public sealed partial class TowerShop
{
    private readonly int[] animatedOffers=Enumerable.Repeat(-1,TowerStats.OfferCount).ToArray();
    private readonly bool[] animatedSold=new bool[TowerStats.OfferCount];
    private readonly float[] offerAnimationAt=new float[TowerStats.OfferCount];
    private readonly int[] animatedAffinity=Enumerable.Repeat(-1,TowerStats.TraitCount).ToArray();
    private readonly float[] affinityAnimationAt=new float[TowerStats.TraitCount];

    private void ObserveOfferAnimation(int index,int offer,bool isSold)
    {
        if(animatedOffers[index]!=offer||animatedSold[index]&&!isSold)
            offerAnimationAt[index]=Time.unscaledTime+index*.035f;
        animatedOffers[index]=offer;animatedSold[index]=isSold;
    }
    private void ObserveAffinityAnimation(int trait,int value)
    {
        var rules=progression.shardUpgrades;
        int Level(int affinity)=>new[]{0,rules.secondTowerAffinity,rules.thirdTowerAffinity,rules.upgradeAffinity[2],rules.upgradeAffinity[3]}.Count(t=>affinity>=t);
        if(animatedAffinity[trait]>=0&&Level(value)>Level(animatedAffinity[trait]))affinityAnimationAt[trait]=Time.unscaledTime;
        animatedAffinity[trait]=value;
    }
    private void UpdateShopAnimations()
    {
        float Pulse(float started,float duration,float strength)
        {
            float t=(Time.unscaledTime-started)/duration;
            return started>0&&t>=0&&t<1?1+Mathf.Sin(t*Mathf.PI)*strength:1;
        }
        for(int i=0;i<buttons.Length;i++)if(buttons[i]!=null)
            buttons[i].transform.localScale=Vector3.one*Pulse(offerAnimationAt[i],.35f,.06f);
        for(int i=0;i<affinityEntries.Length;i++)if(affinityEntries[i]!=null)
            affinityEntries[i].transform.localScale=Vector3.one*Pulse(affinityAnimationAt[i],.65f,.08f);
    }
    private void JournalTab(Transform parent,string title,int index,UnityEngine.Events.UnityAction action)
    {
        var tab=HoverFrame(title,parent);tab.GetComponent<TowerBuyFrame>().raycastTarget=true;
        Layout(tab,new Vector2(0,1),new Vector2(0,1),new Vector2(20+index*141,-152),new Vector2(154+index*141,-119));
        tab.gameObject.AddComponent<Button>().onClick.AddListener(action);
        tab.GetComponent<TowerBuyFrame>().Selected=index==treeTrait;
        var label=Label(title,tab,13,TextAnchor.MiddleCenter);label.text=title;
        Layout(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(3,0),new Vector2(-3,0));
        if(index<TowerStats.TraitCount)
        {
            var badge=TraitWidgetShape.Add(tab,"Trait badge",true,TowerPresentation.TraitColour(index));
            Layout(badge.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(5,-12),new Vector2(29,12));
            var art=TowerPresentation.TraitIcon(index);
            if(art!=null){var icon=HudIcon.Portrait(badge.transform,art,2);icon.raycastTarget=false;}
            Layout(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(32,0),new Vector2(-3,0));
        }
    }
    private void JournalNavigation(Transform panel)
    {
        for(int i=0;i<TowerStats.TraitCount;i++){int trait=i;JournalTab(panel,TowerPresentation.TraitName(i),i,()=>OpenTree(trait));}
    }
    private void BuildJournalButton()
    {
        var button=HoverFrame("Journal",uiRoot.transform);button.GetComponent<TowerBuyFrame>().raycastTarget=true;
        Layout(button,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-50),new Vector2(130,-14));
        button.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenTree());
        var label=Label("Journal label",button,16,TextAnchor.MiddleCenter);label.text="TOWER JOURNAL";
        Layout(label.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        button.gameObject.AddComponent<TowerHover>().Content=()=>"Browse tower traits, affinity milestones and upgrades.";
    }
    private RectTransform journalMonsterInfo;
    private void HideJournalMonsterInfo(){if(journalMonsterInfo!=null)journalMonsterInfo.gameObject.SetActive(false);}
    private void ShowJournalMonsterInfo(MonsterDefinition unit)
    {
        HideTraitTowerHover();
        if(journalMonsterInfo!=null){journalMonsterInfo.gameObject.SetActive(false);Destroy(journalMonsterInfo.gameObject);}
        var summary=match?.Summary;
        journalMonsterInfo=MatchHud.CreateMonsterInfo(uiRoot.transform,unit,!menuJournalMode&&match!=null&&match.Session.PlayerCount==1,
            summary?.summonHealthScale??1,summary?.summonSpeedScale??1);
        journalMonsterInfo.SetAsLastSibling();
    }
    private bool JournalUnitAtMilestone(Transform band,int affinity)
    {
        var catalog=Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog");
        var unit=catalog?.Entries.Where(a=>a!=null).Select(a=>a.CreateDefinition()).FirstOrDefault(d=>d.shopTrait==treeTrait&&d.shopAffinityRequired==affinity);
        if(unit==null)return false;
        var portrait=HoverFrame("Unit portrait",band);portrait.GetComponent<TowerBuyFrame>().raycastTarget=true;
        Layout(portrait,new Vector2(0,1),new Vector2(0,1),new Vector2(282,-160),new Vector2(400,-12));
        var image=HudIcon.Portrait(portrait,ValleyTD.Monsters.MonsterPresentation.Icon(unit.id),5);
        Layout(image.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,32),new Vector2(-6,-6));
        var name=Label("Tower name",portrait,14,TextAnchor.MiddleCenter);name.text=unit.displayName;
        Layout(name.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(4,4),new Vector2(-4,35));
        var hover=portrait.gameObject.AddComponent<TowerHover>();hover.CustomPopup=true;
        hover.HoverStarted=()=>ShowJournalMonsterInfo(unit);hover.HoverEnded=HideJournalMonsterInfo;
        return true;
    }
    private void ExtendJournal(RectTransform panel)
    {
        JournalNavigation(panel);
        if(menuJournalMode)
            foreach(var milestone in traitMilestones)milestone.label.text="Affinity "+milestone.affinity;
        treeLegend.gameObject.SetActive(false);
        ApplyJournalTheme(panel);
    }
}
