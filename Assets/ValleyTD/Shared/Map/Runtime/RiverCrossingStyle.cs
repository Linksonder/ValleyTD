using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class RiverCrossingStyle : MonoBehaviour
{
    public enum CrossingStyle { WoodenBridge, GrassTunnel }
    [SerializeField] private CrossingStyle style = CrossingStyle.WoodenBridge;
    [SerializeField, HideInInspector] private GameObject woodenBridge;
    [SerializeField, HideInInspector] private GameObject grassTunnel;
    public CrossingStyle Style => style;

    public void Configure(GameObject bridge, GameObject tunnel)
    {
        woodenBridge = bridge; grassTunnel = tunnel; Apply();
    }
    public void SetStyle(CrossingStyle value) { style = value; Apply(); }
    private void OnEnable() => Apply();
    private void Update() => Apply();
    private void Apply()
    {
        bool bridge = style == CrossingStyle.WoodenBridge;
        if (woodenBridge != null && woodenBridge.activeSelf != bridge) woodenBridge.SetActive(bridge);
        if (grassTunnel != null && grassTunnel.activeSelf == bridge) grassTunnel.SetActive(!bridge);
    }
}
