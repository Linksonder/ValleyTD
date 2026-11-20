using UnityEngine;

// Saved terrain metadata; the water and crossings are ordinary editable scene objects.
[DisallowMultipleComponent]
public sealed class RiverHex : MonoBehaviour
{
    public bool isCrossing;
    public float crossingHeight = 1f;
    [HideInInspector] public float originalHeight;
    [HideInInspector] public Material originalSurface;
    [HideInInspector] public bool decorationsWereActive;
    [HideInInspector] public bool rendererWasEnabled = true;
}


