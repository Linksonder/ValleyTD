using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Pans the view over the map without changing its height or angle.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MapCameraController : MonoBehaviour
{
    [SerializeField] private HexMap map;
    [SerializeField, Min(0.1f)] private float moveSpeed = 8f;
    [SerializeField] private bool arrowKeys = true;
    [SerializeField] private bool mouseEdgeScrolling = true;
    [SerializeField, Range(2f, 64f)] private float edgeSize = 18f;
    [SerializeField, Min(0f), Tooltip("How far the view centre stays inside the outer map edges, in world units.")]
    private float boundaryInset = 0.5f;

    private Camera view;
    private Bounds mapBounds;
    private bool hasBounds;
    private float nextBoundsRefresh;

    private void Awake() => view = GetComponent<Camera>();
    private void Start() => RefreshBounds();
    public void SetMap(HexMap value) { map = value; RefreshBounds(); }

    /// <summary>Also called periodically so expanding or moving the grid updates the camera limits.</summary>
    public void RefreshBounds()
    {
        if (map == null) map = FindFirstObjectByType<HexMap>();
        hasBounds = map != null && map.TryGetWorldBounds(out mapBounds);
        nextBoundsRefresh = Time.unscaledTime + 0.5f;
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextBoundsRefresh) RefreshBounds();
        if (!Application.isFocused || !hasBounds) return;
        Vector2 input = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (arrowKeys && keyboard != null)
        {
            input.x = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
        }
        if (mouseEdgeScrolling && Mouse.current != null &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Mouse.current.position.ReadValue(), view.pixelRect, edgeSize);
#else
        if (arrowKeys)
        {
            input.x = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            input.y = (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        }
        if (mouseEdgeScrolling && Input.mousePresent &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Input.mousePosition, view.pixelRect, edgeSize);
#endif
        Pan(input, Time.unscaledDeltaTime);
    }

    internal static Vector2 GetEdgeInput(Vector2 pointer, Rect viewport, float border)
    {
        // In the editor this also prevents scrolling when the pointer leaves the Game view.
        if (viewport.width <= 0f || viewport.height <= 0f || !viewport.Contains(pointer)) return Vector2.zero;
        float width = Mathf.Min(border, viewport.width * 0.25f);
        float height = Mathf.Min(border, viewport.height * 0.25f);
        return new Vector2(
            pointer.x < viewport.xMin + width ? -1f : pointer.x > viewport.xMax - width ? 1f : 0f,
            pointer.y < viewport.yMin + height ? -1f : pointer.y > viewport.yMax - height ? 1f : 0f);
    }

    internal void Pan(Vector2 input, float deltaTime)
    {
        if (!hasBounds || input.sqrMagnitude < 0.0001f || deltaTime <= 0f) return;
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector2 direction = Vector2.ClampMagnitude(input, 1f);
        Vector3 movement = (right * direction.x + forward * direction.y) * (moveSpeed * deltaTime);

        // Clamp the point the camera looks at, rather than its position behind the map.
        var ground = new Plane(Vector3.up, new Vector3(0f, mapBounds.center.y, 0f));
        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!ground.Raycast(ray, out float distance)) return;
        Vector3 focus = ray.GetPoint(distance);
        Vector3 destination = focus + movement;
        float insetX = Mathf.Min(boundaryInset, mapBounds.extents.x);
        float insetZ = Mathf.Min(boundaryInset, mapBounds.extents.z);
        destination.x = Mathf.Clamp(destination.x, mapBounds.min.x + insetX, mapBounds.max.x - insetX);
        destination.z = Mathf.Clamp(destination.z, mapBounds.min.z + insetZ, mapBounds.max.z - insetZ);
        transform.position += new Vector3(destination.x - focus.x, 0f, destination.z - focus.z);
    }
}
