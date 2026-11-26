using UnityEngine;

/// <summary>Authored detailed scene: original map art, a hex grid and two read-only copies.</summary>
public sealed class V2DetailScene : MonoBehaviour
{
    [Min(1f), Tooltip("Vertical half-span of the closest gameplay view. Smaller values bring the perspective camera closer; overview framing is independent.")]
    public float closeGameplaySize=4.5f;
    public float spacing=28;
    public float ringRotation=30;
    public HexMap[] neighbours=new HexMap[2];
}
