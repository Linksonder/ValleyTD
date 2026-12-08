using UnityEngine;

/// <summary>Slow cosmetic rotation for menu scenery and other decorative objects.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Valley TD/Scenery/Simple Rotation")]
public sealed class SimpleRotation : MonoBehaviour
{
    [SerializeField, Tooltip("Rotation speed around each axis, in degrees per second.")]
    private Vector3 degreesPerSecond = new Vector3(0f, 8f, 0f);
    [SerializeField, Tooltip("Self rotates around the object's own axes; World uses the scene axes.")]
    private Space rotationSpace = Space.Self;
    [SerializeField, Tooltip("Keep decorative rotation moving while gameplay is paused.")]
    private bool useUnscaledTime = true;

    private void Update()
    {
        float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        transform.Rotate(degreesPerSecond * deltaTime, rotationSpace);
    }
}
