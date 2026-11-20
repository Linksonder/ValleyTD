using UnityEngine;

[DisallowMultipleComponent]
public sealed class TowerModule : MonoBehaviour
{
    [SerializeField, Tooltip("Attachment for the next structural module.")]
    private Transform nextSocket;
    [SerializeField] private Transform doorSocket;
    [SerializeField, Tooltip("Standing surface for a unit or cannon, with Y pointing up.")]
    private Transform occupantSocket;

    public Transform NextSocket => nextSocket;
    public Transform DoorSocket => doorSocket;
    public Transform OccupantSocket => occupantSocket;
}
