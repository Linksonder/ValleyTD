using System.Linq;
using UnityEngine;
using ValleyTD.Match;

public static class SceneBoardDefinition
{
    public static BoardDefinition Read(HexMap map,HexEnemyRoute route)
    {
        var tiles=map.GetComponentsInChildren<HexTile>().OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y);
        return new BoardDefinition(tiles.Select(t=>new BoardDefinition.Cell{x=t.GridPosition.x,y=t.GridPosition.y,position=t.transform.position-map.transform.position,
            height=t.SurfaceHeight,river=t.IsRiver,crossing=t.TryGetComponent(out RiverHex water)&&water.isCrossing,tower=t.TowerSlot.Tower!=null,towerKind=TowerIdentity.Read(t.TowerSlot.Tower)}).ToArray(),route.SpawnTile.GridPosition,route.GoalTile.GridPosition,map.GetComponent<SixPortalMap>()?.PortalCoordinates,map.GetComponent<SixPortalMap>()?.fixedPortalRoute??false);
    }
}
