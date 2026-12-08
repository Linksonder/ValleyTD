using System.Collections.Generic;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers.Behaviors;

public sealed partial class TowerShop
{
    readonly List<GameObject> sanctuaryHexes=new List<GameObject>();
    Mesh sanctuaryHexMesh;
    Material sanctuaryGold,sanctuaryBlue,sanctuaryGoldEdge,sanctuaryBlueEdge;
    int sanctuarySelectedCell=-1;

    ITowerInfluence OfferInfluence(int index)=>PrefabFor(offers[index])?.GetComponent<TowerInfluenceSource>()?.Behavior??
        TowerBehaviors.Influence(progression.Card((OfferKind)offers[index])?.kind??TowerKind.Paladin);
    ITowerInfluence PlacedInfluence(int cell)=>tiles[cell].TowerSlot?.Tower?.GetComponent<TowerInfluenceSource>()?.Behavior??TowerBehaviors.Influence(KindAt(cell));

    void UpdateSanctuaryCoverage(HexTile hovered=null)
    {
        HexTile source=null;
        ITowerInfluence influence=null;
        if(!IsSpectating&&!HexPlacementRequired&&tiles!=null&&!(treePanel!=null&&treePanel.activeSelf))
        {
            if(selected>=0&&OfferInfluence(selected)!=null&&hovered!=null&&ValidTarget(hovered))source=hovered;
            else if(selected<0&&sanctuarySelectedCell>=0&&Occupied(sanctuarySelectedCell)&&PlacedInfluence(sanctuarySelectedCell)!=null)source=tiles[sanctuarySelectedCell];
        }
        if(source==null){foreach(var hex in sanctuaryHexes)hex.SetActive(false);return;}
        influence=selected>=0?OfferInfluence(selected):PlacedInfluence(sanctuarySelectedCell);
        if(sanctuaryHexMesh==null)
        {
            sanctuaryHexMesh=new Mesh{name="Sanctuary coverage hex"};var vertices=new Vector3[7];var triangles=new int[18];
            for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;vertices[i+1]=new Vector3(Mathf.Cos(angle)*.91f,0,Mathf.Sin(angle)*.91f);triangles[i*3]=0;triangles[i*3+1]=(i+1)%6+1;triangles[i*3+2]=i+1;}
            sanctuaryHexMesh.vertices=vertices;sanctuaryHexMesh.triangles=triangles;sanctuaryHexMesh.RecalculateNormals();
            sanctuaryGold=PlacementMaterial("PlacementBuild",new Color(1,.69f,.12f,.58f));sanctuaryGold.renderQueue=3010;
            sanctuaryBlue=PlacementMaterial("PlacementBuild",new Color(.08f,.55f,1,.5f));sanctuaryBlue.renderQueue=3010;
            sanctuaryGoldEdge=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(1,.76f,.22f)};
            sanctuaryBlueEdge=new Material(sanctuaryGoldEdge){color=new Color(.2f,.7f,1)};
        }
        int used=0;
        foreach(var tile in tiles)
        {
            var role=influence.PreviewAt(source.GridPosition,tile.GridPosition);
            if(selected<0&&KindAt(sanctuarySelectedCell)==TowerKind.SanctuaryOfGrace)
            {
                var state=liveProgressionBoard?.UpgradeStates[sanctuarySelectedCell]??progressionSnapshot?.upgradeStates?[sanctuarySelectedCell];
                int distance=HexRange.Distance(source.GridPosition,tile.GridPosition);
                role=distance==0?HexPreviewRole.Placement:distance<=1+Mathf.RoundToInt(progression.shardUpgrades.Modifier(state,UpgradeStat.AuraRadius))?HexPreviewRole.Support:HexPreviewRole.None;
            }
            if(role==HexPreviewRole.None)continue;
            bool center=role==HexPreviewRole.Placement;
            GameObject hex;
            if(used<sanctuaryHexes.Count)hex=sanctuaryHexes[used];
            else
            {
                hex=new GameObject("Sanctuary coverage",typeof(MeshFilter),typeof(MeshRenderer));hex.transform.SetParent(transform,false);
                hex.GetComponent<MeshFilter>().sharedMesh=sanctuaryHexMesh;
                var renderer=hex.GetComponent<MeshRenderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                var edge=hex.AddComponent<LineRenderer>();edge.useWorldSpace=false;edge.loop=true;edge.positionCount=6;edge.startWidth=edge.endWidth=.035f;
                for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;edge.SetPosition(i,new Vector3(Mathf.Cos(angle)*.93f,.009f,Mathf.Sin(angle)*.93f));}
                sanctuaryHexes.Add(hex);
            }
            hex.GetComponent<MeshRenderer>().sharedMaterial=center?sanctuaryBlue:sanctuaryGold;
            hex.GetComponent<LineRenderer>().sharedMaterial=center?sanctuaryBlueEdge:sanctuaryGoldEdge;
            hex.transform.position=tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.045f));hex.transform.rotation=tile.transform.rotation;hex.transform.localScale=tile.transform.lossyScale;
            hex.SetActive(true);used++;
        }
        for(int i=used;i<sanctuaryHexes.Count;i++)sanctuaryHexes[i].SetActive(false);
    }

    void DisposeSanctuaryCoverage()
    {
        foreach(var hex in sanctuaryHexes)if(hex!=null)Destroy(hex);
        if(sanctuaryHexMesh!=null)Destroy(sanctuaryHexMesh);
        if(sanctuaryGold!=null)Destroy(sanctuaryGold);if(sanctuaryBlue!=null)Destroy(sanctuaryBlue);
        if(sanctuaryGoldEdge!=null)Destroy(sanctuaryGoldEdge);if(sanctuaryBlueEdge!=null)Destroy(sanctuaryBlueEdge);
    }
}
