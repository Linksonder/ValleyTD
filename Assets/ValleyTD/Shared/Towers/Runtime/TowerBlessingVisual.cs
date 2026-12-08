using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValleyTD.Match;

/// <summary>Derived from board occupancy for both live and network boards.</summary>
public sealed class TowerBlessingVisual : IDisposable
{
    readonly HexTile[] tiles;
    readonly TowerProgressionSettings progression;
    readonly BoardDefinition definition;
    readonly Transform parent;
    readonly Transform[] markers, stars;
    readonly LineRenderer[] hexOutlines;
    readonly Vector3[] positions;
    readonly ModularTower[] anchoredTowers;
    readonly Vector3[] localAnchors;
    readonly Quaternion[] starRotations;
    readonly GameObject starPrefab;
    readonly Material gold, highlight, glow;
    readonly Mesh quad;
    float age;
    public bool IsBlessed(int cell)=>markers[cell]!=null&&markers[cell].gameObject.activeSelf;

    public TowerBlessingVisual(HexTile[] tiles,TowerProgressionSettings progression,Transform parent,bool boardCoordinates=true)
    {
        this.tiles=tiles;this.progression=progression;this.parent=parent;
        markers=new Transform[tiles.Length];stars=new Transform[tiles.Length];positions=new Vector3[tiles.Length];
        hexOutlines=new LineRenderer[tiles.Length];
        anchoredTowers=new ModularTower[tiles.Length];localAnchors=new Vector3[tiles.Length];
        starRotations=new Quaternion[tiles.Length];
        if(boardCoordinates&&tiles.Length>1)definition=new BoardDefinition(tiles.Select(t=>new BoardDefinition.Cell{x=t.GridPosition.x,y=t.GridPosition.y}).ToArray(),tiles[0].GridPosition,tiles[tiles.Length-1].GridPosition);
        starPrefab=Resources.Load<GameObject>("Effects/BlessingStar");
        gold=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(1,.64f,.12f)};
        highlight=new Material(gold){color=new Color(1,.91f,.45f)};
        var shader=Resources.Load<Shader>("ProjectileOrbFlare");
        if(shader!=null)
        {
            glow=new Material(shader);glow.SetColor("_Tint",new Color(1,.68f,.12f,.24f));glow.SetFloat("_DepthOffset",0);glow.SetFloat("_Star",0);
            quad=new Mesh{name="Blessing halo quad"};
            quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
            quad.triangles=new[]{0,1,2,0,2,3};quad.bounds=new Bounds(Vector3.zero,Vector3.one*1.5f);
        }
    }

    public void Apply(BoardSnapshot board)
    {
        var kinds=System.Array.ConvertAll(board.towerKinds,k=>(TowerKind)k);
        for(int cell=0;cell<tiles.Length;cell++)
        {
            bool covered=false;
            for(int source=0;source<tiles.Length&&!covered;source++)
                if(source!=cell&&board.towers[source]&&kinds[source]==TowerKind.SanctuaryOfGrace)covered=HexRange.Distance(tiles[source].GridPosition,tiles[cell].GridPosition)<=1+Mathf.RoundToInt(progression.shardUpgrades.Modifier(board.upgradeStates?[source],UpgradeStat.AuraRadius));
            SetBlessed(cell,covered&&board.towers[cell]&&progression.Find(kinds[cell])?.attack!=TowerAttack.Support);
            SetCovered(cell,covered);
        }
        Step(0);
    }

    public void SetCovered(int cell,bool covered)
    {
        if(tiles[cell]==null)return;
        if(!covered){if(hexOutlines[cell]!=null)hexOutlines[cell].gameObject.SetActive(false);return;}
        var tile=tiles[cell];
            if(hexOutlines[cell]==null)
            {
                var hex=new GameObject("Blessed hex outline",typeof(LineRenderer));
                hex.transform.SetParent(tile.transform,false);
                var outline=hex.GetComponent<LineRenderer>();hexOutlines[cell]=outline;
                outline.useWorldSpace=false;outline.loop=true;outline.positionCount=6;
                outline.startWidth=outline.endWidth=.045f;outline.sharedMaterial=highlight;
                outline.shadowCastingMode=ShadowCastingMode.Off;outline.receiveShadows=false;
                outline.alignment=LineAlignment.TransformZ;
                // Put the line in the tile's XZ plane so it reads as a ground marking.
                hex.transform.localRotation=Quaternion.Euler(90,0,0);
                for(int i=0;i<6;i++)
                {
                    float angle=i*Mathf.PI/3;
                    outline.SetPosition(i,new Vector3(Mathf.Cos(angle)*.93f,Mathf.Sin(angle)*.93f,0));
                }
            }
            hexOutlines[cell].transform.localPosition=Vector3.up*(tile.SurfaceHeight+.055f);
            hexOutlines[cell].gameObject.SetActive(true);
    }

    public void SetBlessed(int cell,bool blessed)
    {
            if(!blessed)
            {
                if(markers[cell]!=null)markers[cell].gameObject.SetActive(false);
                if(hexOutlines[cell]!=null)hexOutlines[cell].gameObject.SetActive(false);
                return;
            }
            var tile=tiles[cell];
            if(starPrefab==null)return;
            if(markers[cell]==null)
            {
                var root=new GameObject("Sanctuary blessing");markers[cell]=root.transform;root.transform.SetParent(parent,false);
                var star=UnityEngine.Object.Instantiate(starPrefab,root.transform,false);stars[cell]=star.transform;star.transform.localScale*=.34f;
                starRotations[cell]=star.transform.localRotation;
                foreach(var renderer in star.GetComponentsInChildren<MeshRenderer>())
                {renderer.sharedMaterials=new[]{gold,highlight};renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
                if(glow!=null)
                {
                    var halo=new GameObject("Soft golden aura",typeof(MeshFilter),typeof(MeshRenderer));halo.transform.SetParent(root.transform,false);halo.transform.localScale=Vector3.one*.95f;
                    halo.GetComponent<MeshFilter>().sharedMesh=quad;var renderer=halo.GetComponent<MeshRenderer>();renderer.sharedMaterial=glow;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                }
            }
            var tower=tile.TowerSlot.Tower;
            if(tower!=null)
            {
                if(anchoredTowers[cell]!=tower)
                {
                    // Capture once per tower. Animated rings, beams and projectiles must not
                    // drag the status marker up and reset it as their bounds change.
                    float top=tile.transform.TransformPoint(Vector3.up*tile.SurfaceHeight).y;
                    foreach(var renderer in tower.GetComponentsInChildren<Renderer>())top=Mathf.Max(top,renderer.bounds.max.y);
                    localAnchors[cell]=tower.transform.InverseTransformPoint(new Vector3(tile.transform.position.x,top+.32f,tile.transform.position.z));
                    anchoredTowers[cell]=tower;
                }
                positions[cell]=tower.transform.TransformPoint(localAnchors[cell]);
            }
            else positions[cell]=tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.32f));
            markers[cell].gameObject.SetActive(true);
        Step(0);
    }

    public void Step(float dt)
    {
        age+=dt;
        for(int i=0;i<markers.Length;i++)if(markers[i]!=null&&markers[i].gameObject.activeSelf)
        {
            markers[i].position=positions[i]+Vector3.up*(Mathf.Sin(age*2+i*.7f)*.055f);
            stars[i].localRotation=Quaternion.Euler(0,age*35+i*29,0)*starRotations[i];
        }
    }

    public void Dispose()
    {
        foreach(var marker in markers)if(marker!=null)UnityEngine.Object.Destroy(marker.gameObject);
        foreach(var outline in hexOutlines)if(outline!=null)UnityEngine.Object.Destroy(outline.gameObject);
        UnityEngine.Object.Destroy(gold);UnityEngine.Object.Destroy(highlight);
        if(glow!=null)UnityEngine.Object.Destroy(glow);if(quad!=null)UnityEngine.Object.Destroy(quad);
    }
}
