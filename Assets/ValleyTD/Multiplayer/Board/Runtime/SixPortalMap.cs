using System.Linq;
using UnityEngine;

/// <summary>Opt-in marker and socket data for the V2 map. No neighbour simulations.</summary>
public sealed class SixPortalMap : MonoBehaviour
{
    public bool fixedPortalRoute=true;
    public HexTile[] portals=new HexTile[6];
    public Vector3 Centre=>GetComponentsInChildren<HexTile>().Aggregate(Vector3.zero,(sum,t)=>sum+t.transform.position)/GetComponentsInChildren<HexTile>().Length;
    public Vector2Int[] PortalCoordinates=>portals.Select(t=>t.GridPosition).ToArray();
}
