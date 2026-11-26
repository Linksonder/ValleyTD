// Run in the isolated SanctuaryStandalone project against the compiled production runtime.
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class StandaloneInfluenceTests
{
    GameObject root;
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    HexTile Tile(int x,int y,Vector3 laneOffset)
    {
        var obj=new GameObject("Test hex");obj.transform.SetParent(root.transform,false);
        var tile=obj.AddComponent<HexTile>();Set(tile,"gridPosition",new Vector2Int(x,y));Set(tile,"height",2f);
        obj.transform.position=laneOffset+new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3));
        return tile;
    }
    GameObject Tower(HexTile tile)
    {
        var obj=new GameObject("Test tower");
        var slot=tile.GetComponentInChildren<HexTowerSlot>();obj.transform.SetParent(slot.transform,false);
        obj.AddComponent<ModularTower>();return obj;
    }
    [UnityTest]
    public IEnumerator MovingTowerEffectsDoNotPullTheBlessingStarUpward()
    {
        root=new GameObject("Stable star anchor checks");
        Tower(Tile(2,2,Vector3.zero)).AddComponent<SanctuaryTower>();
        var target=Tower(Tile(2,3,Vector3.zero));
        var effect=GameObject.CreatePrimitive(PrimitiveType.Cube);
        effect.transform.SetParent(target.transform,false);effect.transform.localPosition=Vector3.up;
        yield return null;yield return null;
        var marker=System.Array.Find(root.GetComponentsInChildren<Transform>(),t=>t.name=="Sanctuary blessing");
        Assert.That(marker,Is.Not.Null);float initialY=marker.position.y;
        for(int i=0;i<8;i++)
        {
            effect.transform.localPosition=Vector3.up*(2+i*.5f);
            yield return null;yield return null;
            Assert.That(Mathf.Abs(marker.position.y-initialY),Is.LessThan(.12f),"Animated renderer moved the star anchor");
        }
        effect.transform.localPosition=Vector3.zero;yield return null;yield return null;
        Assert.That(Mathf.Abs(marker.position.y-initialY),Is.LessThan(.12f));
    }
    [UnityTest]
    public IEnumerator CoverageIncludesSixEmptyOrOccupiedNeighboursAndRecognizesSunspire()
    {
        root=new GameObject("Coverage checks");
        var source=Tower(Tile(2,2,Vector3.zero)).AddComponent<SanctuaryTower>();
        var neighbours=new[]{new Vector2Int(2,3),new Vector2Int(3,2),new Vector2Int(3,1),new Vector2Int(2,1),new Vector2Int(1,1),new Vector2Int(1,2)};
        GameObject beacon=null;
        foreach(var p in neighbours)
        {
            var tile=Tile(p.x,p.y,Vector3.zero);
            if(beacon==null){beacon=Tower(tile);var identity=beacon.AddComponent<TowerIdentity>();Set(identity,"kind",ValleyTD.Match.TowerKind.SunspireBeacon);}
        }
        Tile(2,4,Vector3.zero);
        yield return null;yield return null;
        Assert.That(beacon.GetComponent<TowerBuffReceiver>().AttackSpeedBonus,Is.EqualTo(.2f));
        Assert.That(System.Array.FindAll(root.GetComponentsInChildren<Transform>(),t=>t.name=="Blessed hex outline"&&t.gameObject.activeInHierarchy).Length,Is.EqualTo(6));
        source.enabled=false;yield return null;
        Assert.That(System.Array.FindAll(root.GetComponentsInChildren<Transform>(),t=>t.name=="Blessed hex outline"&&t.gameObject.activeInHierarchy),Is.Empty);
    }
    [UnityTest]
    public IEnumerator PrefabAdapterBuffsAttackScriptsAndShowsOneMarkerWithoutStacking()
    {
        root=new GameObject("Standalone influence checks");
        var source=Tower(Tile(2,2,Vector3.zero)).AddComponent<SanctuaryTower>();
        var target=Tower(Tile(2,3,Vector3.zero));var arrows=target.AddComponent<ArrowTower>();
        var second=Tower(Tile(3,3,Vector3.zero)).AddComponent<SanctuaryTower>();
        var rune=Tower(Tile(3,2,Vector3.zero)).AddComponent<RunekeeperLaserTower>();
        var otherLane=Tower(Tile(2,3,Vector3.right*20)).AddComponent<ArrowTower>();
        yield return null;yield return null;
        var buffs=target.GetComponent<TowerBuffReceiver>();
        Assert.That(buffs.AttackSpeedBonus,Is.EqualTo(.2f));
        Assert.That(buffs.DamageBonus,Is.EqualTo(.2f));Assert.That(arrows.EffectiveDamage,Is.EqualTo(24));
        Assert.That(arrows.EffectiveShotsPerSecond,Is.EqualTo(1.2f).Within(.0001f));
        Assert.That(rune.EffectiveTickInterval,Is.EqualTo(.25f/1.2f).Within(.0001f));
        Assert.That(otherLane.EffectiveShotsPerSecond,Is.EqualTo(1));
        var markers=root.GetComponentsInChildren<Transform>();
        Assert.That(System.Array.FindAll(markers,t=>t.name=="Sanctuary blessing"&&t.gameObject.activeInHierarchy).Length,Is.EqualTo(2));
        source.enabled=false;
        Assert.That(buffs.AttackSpeedBonus,Is.EqualTo(.2f));
        Assert.That(buffs.DamageBonus,Is.EqualTo(.2f));Assert.That(arrows.EffectiveDamage,Is.EqualTo(24));
        second.enabled=false;yield return null;yield return null;
        Assert.That(buffs.DamageBonus,Is.Zero);Assert.That(arrows.EffectiveDamage,Is.EqualTo(20));
        Assert.That(buffs.AttackSpeedBonus,Is.Zero);Assert.That(arrows.EffectiveShotsPerSecond,Is.EqualTo(1));
        Assert.That(System.Array.FindAll(root.GetComponentsInChildren<Transform>(),t=>t.name=="Sanctuary blessing"&&t.gameObject.activeInHierarchy),Is.Empty);
        source.enabled=true;yield return null;
        Assert.That(buffs.AttackSpeedBonus,Is.EqualTo(.2f));
        Assert.That(buffs.DamageBonus,Is.EqualTo(.2f));Assert.That(arrows.EffectiveDamage,Is.EqualTo(24));
    }
    [UnityTearDown]
    public IEnumerator Cleanup(){if(root!=null)Object.Destroy(root);yield return null;}
}
