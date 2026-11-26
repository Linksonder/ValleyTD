using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Two terrain-and-tower-only read-only board views. They consume the existing simulation/snapshots.</summary>
public sealed class NeighbourBoardViews : IDisposable
{
    private readonly MatchRuntime runtime;
    private readonly HexMap[] maps=new HexMap[2];
    private readonly BoardVisual[] visuals=new BoardVisual[2];
    public int VisibleCount { get; private set; }
    public NeighbourBoardViews(MatchRuntime match,HexMap source,ModularTower prefab,HexMap[] authored=null)
    {
        runtime=match;
        for(int i=0;i<2;i++)
        {
            if(authored!=null&&i<authored.Length&&authored[i]!=null){authored[i].gameObject.SetActive(false);UnityEngine.Object.Destroy(authored[i].gameObject);}
            var clone=UnityEngine.Object.Instantiate(source.gameObject);SceneManager.MoveGameObjectToScene(clone,source.gameObject.scene);clone.name="Read-only neighbour board "+i;clone.SetActive(false);
            foreach(var presenter in clone.GetComponents<SixPortalPresentation>()){presenter.enabled=false;UnityEngine.Object.Destroy(presenter);}
            foreach(var detail in clone.GetComponents<V2DetailScene>())UnityEngine.Object.Destroy(detail);
            foreach(var decoration in clone.GetComponentsInChildren<HexDecorations>(true))decoration.gameObject.SetActive(false);
            if(clone.GetComponent<NeighbourBoardMarker>()==null)clone.AddComponent<NeighbourBoardMarker>();
            foreach(var route in clone.GetComponentsInChildren<HexEnemyRoute>(true))route.enabled=false;
            maps[i]=clone.GetComponent<HexMap>();visuals[i]=new BoardVisual(maps[i],prefab,source.gameObject.scene,terrainAndTowersOnly:true);visuals[i].SetVisible(false);
        }
    }
    public void Update(bool visible,int attacker,int target,Vector3 leftCentre,Quaternion leftRotation,Vector3 rightCentre,Quaternion rightRotation,Vector3 sourceCentre,Camera camera)
    {
        VisibleCount=0;
        for(int i=0;i<2;i++)
        {
            int player=i==0?attacker:target;
            bool ready=visible&&player>=0;
            BoardSnapshot snapshot=null;
            if(ready&&runtime.Engine==null){snapshot=runtime.GetBoard(player);ready=snapshot!=null;}
            maps[i].gameObject.SetActive(ready);visuals[i].SetVisible(ready);if(!ready)continue;
            Quaternion rotation=i==0?leftRotation:rightRotation;Vector3 centre=i==0?leftCentre:rightCentre;
            maps[i].transform.SetPositionAndRotation(centre-rotation*sourceCentre,rotation);
            if(runtime.Engine!=null)visuals[i].ApplyLive(runtime.Engine.Boards[player],player,runtime.Sequence,runtime.Engine.Rules.tickSeconds);
            else visuals[i].Apply(snapshot);
            visuals[i].Update(Time.unscaledDeltaTime,camera);VisibleCount++;
        }
    }
    public void Dispose()
    {
        for(int i=0;i<2;i++){visuals[i]?.Dispose();if(maps[i]!=null)UnityEngine.Object.Destroy(maps[i].gameObject);}
    }
}
