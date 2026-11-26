using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
public static class SporeBoltChecks
{
    public static void Inspect()
    {
        SporebornWeaponSetup.Repair();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.prefab");
        var tower=UnityEngine.Object.Instantiate(prefab);
        foreach(var t in tower.GetComponentsInChildren<Transform>(true))Debug.Log("SPORE_NODE "+t.name+" active="+t.gameObject.activeInHierarchy+" world="+t.position+" local="+t.localPosition+" scale="+t.lossyScale);
        foreach(var r in tower.GetComponentsInChildren<MeshRenderer>(true))Debug.Log("SPORE_RENDER "+r.name+" enabled="+r.enabled+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m==null?"NULL":m.name+" shader="+m.shader.name)));
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var weapon=tower.GetComponent<TowerWeaponView>();
        if(weapon==null)throw new Exception("Gun aiming component missing");
        var pivot=(Transform)typeof(TowerWeaponView).GetField("weaponPivot",flags).GetValue(weapon);
        var muzzle=(Transform)typeof(TowerWeaponView).GetField("muzzle",flags).GetValue(weapon);
        var target=new Vector3(2,.3f,-2);
        tower.GetComponent<SporebornEffects>().PlayAttack(target);
        var heading=muzzle.position-pivot.position;heading.y=0;
        var direction=target-pivot.position;direction.y=0;
        if(Vector3.Dot(heading.normalized,direction.normalized)<.999f)throw new Exception("Gun is not aimed at its shot");
        var bolt=tower.GetComponentInChildren<SporeBoltVisual>();
        var orb=bolt.GetComponentInChildren<MeshRenderer>();
        if(orb.bounds.size.x<.3f||orb.bounds.size.x>.5f)throw new Exception("Projectile size incorrect "+orb.bounds);
        if(Vector3.Distance(orb.bounds.center,muzzle.position)>.01f)throw new Exception("Orb did not spawn at the actual muzzle");
        Debug.Log("SPORE_PROJECTILE_OK "+orb.bounds+" readable="+orb.GetComponent<MeshFilter>().sharedMesh.isReadable);
        typeof(SporeBoltVisual).GetField("elapsed",flags).SetValue(bolt,2f);
        typeof(SporeBoltVisual).GetMethod("Update",flags).Invoke(bolt,null);
        if(bolt.GetComponentsInChildren<MeshRenderer>().Length!=22)throw new Exception("Missing impact spores");
        if(tower.GetComponent<SporebornEffects>().ImpactCount!=1)throw new Exception("Impact callback missing");
        typeof(SporeBoltVisual).GetField("elapsed",flags).SetValue(bolt,.4f);
        typeof(SporeBoltVisual).GetMethod("Update",flags).Invoke(bolt,null);
        var puff=bolt.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Translucent settling puff");
        if(puff.bounds.center.y>=target.y)throw new Exception("Spores rise instead of settling");
        Debug.Log("SPORE_GUN_AND_IMPACT_OK: gun aimed at target, orb at muzzle, burst and settling passed");
        UnityEngine.Object.DestroyImmediate(tower);
    }
}
