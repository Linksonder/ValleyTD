using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Pans and smoothly dollies over the map while preserving the viewing angle.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MapCameraController : MonoBehaviour
{
    [SerializeField] private HexMap map;
    [SerializeField, Tooltip("Keep the camera focus inside the map bounds.")]
    private bool confineToMap = true;
    [SerializeField, Min(0.1f)] private float moveSpeed = 8f;
    [SerializeField] private bool arrowKeys = true;
    [SerializeField] private bool mouseEdgeScrolling = true;
    [SerializeField, Range(2f, 64f)] private float edgeSize = 18f;
    [SerializeField, Min(0f), Tooltip("How far the view centre stays inside the outer map edges, in world units.")]
    private float boundaryInset = 0.5f;
    [SerializeField, Range(.1f, .9f)] private float closestZoom = .3f;
    [SerializeField, Range(1f, 3f)] private float furthestZoom = 1.4f;
    [SerializeField, Min(.01f)] private float zoomPerNotch = .12f;
    private float zoom=1f,targetZoom=1f,initialSize;

    private Camera view;
    private Bounds mapBounds;
    private bool hasBounds;
    private float nextBoundsRefresh;
    private bool dragging, zoomAtPointer;
    private Vector2 previousPointer, zoomPointer;

    private void Awake(){view=GetComponent<Camera>();initialSize=view.orthographicSize;}
    private void Start() => RefreshBounds();
    public void SetMap(HexMap value) { map = value; RefreshBounds(); }
    public void EnableMatchControls()
    {
        enabled = true;
        arrowKeys = confineToMap = true;
        mouseEdgeScrolling = false;
        dragging = zoomAtPointer = false;
        RefreshBounds();
    }
    public struct ViewState
    {
        public Vector3 position;
        public float zoom;
    }
    public ViewState CaptureView()=>new ViewState{position=transform.position,zoom=zoom};
    public void RestoreView(ViewState state)
    {
        transform.position=state.position;
        zoom=targetZoom=state.zoom;
        if(view.orthographic)view.orthographicSize=initialSize*zoom;
        dragging=zoomAtPointer=false;
    }

    // Rebase scroll zoom after framing a tower in the inspection scene.
    public void SetInspectionView(Vector3 position, Quaternion rotation, float size)
    {
        if(view==null)view=GetComponent<Camera>();
        transform.SetPositionAndRotation(position,rotation);
        view.orthographicSize=size;initialSize=size;zoom=targetZoom=1f;
    }


    /// <summary>Also called periodically so expanding or moving the grid updates the camera limits.</summary>
    public void RefreshBounds()
    {
        if (map == null) map = FindFirstObjectByType<HexMap>();
        hasBounds = map != null && map.TryGetWorldBounds(out mapBounds);
        nextBoundsRefresh = Time.unscaledTime + 0.5f;
    }

    private void Update()
    {
        // A disabled Camera can still have an enabled MonoBehaviour (including old map roots).
        if(view==null||!view.isActiveAndEnabled){dragging=false;return;}
        if (Time.unscaledTime >= nextBoundsRefresh) RefreshBounds();
        if (!Application.isFocused || confineToMap && !hasBounds) { dragging = false; return; }
        Vector2 input = Vector2.zero;
        float scroll=0;bool resetZoom=false;
        bool overUI=EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject();
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool typing = selected != null && (selected.GetComponent<UnityEngine.UI.InputField>() != null || selected.GetComponent("TMP_InputField") != null);
        Vector2 pointer = previousPointer;
        bool middleDown = false, middleHeld = false;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if(Mouse.current!=null)
        {
            pointer=Mouse.current.position.ReadValue();
            middleDown=Mouse.current.middleButton.wasPressedThisFrame;
            middleHeld=Mouse.current.middleButton.isPressed;
        }
        if(Mouse.current!=null&&!overUI&&view.pixelRect.Contains(Mouse.current.position.ReadValue()))scroll=Mouse.current.scroll.ReadValue().y/120f;
        if(keyboard!=null)resetZoom=keyboard.homeKey.wasPressedThisFrame;
        if (arrowKeys && keyboard != null && !typing)
        {
            input.x = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
        }
        if (mouseEdgeScrolling && Mouse.current != null &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Mouse.current.position.ReadValue(), view.pixelRect, edgeSize);
#else
        pointer=Input.mousePosition;
        middleDown=Input.GetMouseButtonDown(2);middleHeld=Input.GetMouseButton(2);
        if(!overUI&&view.pixelRect.Contains(Input.mousePosition))scroll=Input.mouseScrollDelta.y;
        resetZoom=Input.GetKeyDown(KeyCode.Home);
        if (arrowKeys && !typing)
        {
            input.x = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            input.y = (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        }
        if (mouseEdgeScrolling && Input.mousePresent &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Input.mousePosition, view.pixelRect, edgeSize);
#endif
        if(resetZoom && !typing){targetZoom=1f;zoomAtPointer=false;}
        else if(Mathf.Abs(scroll)>.0001f)
        {
            targetZoom=Mathf.Clamp(targetZoom*Mathf.Exp(-Mathf.Clamp(scroll,-4f,4f)*zoomPerNotch),closestZoom,furthestZoom);
            zoomPointer=pointer;zoomAtPointer=true;
        }
        if(middleDown&&!overUI&&view.pixelRect.Contains(pointer))
        {
            dragging=true;previousPointer=pointer;zoomAtPointer=false;
            targetZoom=zoom; // Grabbing the map cancels any unfinished scroll motion.
        }
        if(!middleHeld||!view.pixelRect.Contains(pointer))dragging=false;
        if(dragging)
        {
            if(TryGroundPoint(previousPointer,out var before)&&TryGroundPoint(pointer,out var after))MoveGround(before-after);
            previousPointer=pointer;
        }
        // Editor focus changes and slow frames must not turn one input into a large jump.
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
        ApplyZoom(dt);
        if(!dragging)Pan(input, dt);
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
        if ((confineToMap && !hasBounds) || input.sqrMagnitude < 0.0001f || deltaTime <= 0f) return;
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector2 direction = Vector2.ClampMagnitude(input, 1f);
        Vector3 movement = (right * direction.x + forward * direction.y) * (moveSpeed * zoom * deltaTime);
        MoveGround(movement);
    }
    private bool TryGroundPoint(Vector2 screen, out Vector3 point)
    {
        var plane=new Plane(Vector3.up,new Vector3(0,hasBounds?mapBounds.center.y:0,0));
        var ray=view.ScreenPointToRay(screen);
        if(plane.Raycast(ray,out float distance)){point=ray.GetPoint(distance);return true;}
        point=default;return false;
    }
    private void MoveGround(Vector3 movement)
    {
        if (confineToMap)
        {
            // Clamp the point the camera looks at, rather than its position behind the map.
            var ground = new Plane(Vector3.up, new Vector3(0f, mapBounds.center.y, 0f));
            Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!ground.Raycast(ray, out float distance)) return;
            Vector3 focus = ray.GetPoint(distance);
            Vector3 destination = focus + movement;
            float insetX = Mathf.Min(boundaryInset, mapBounds.extents.x);
            float insetZ = Mathf.Min(boundaryInset, mapBounds.extents.z);
            // Existing framing may lie outside the limits. Allow movement inward without
            // snapping the other axis back to the map on the first input/zoom frame.
            destination.x = ClampMovement(focus.x,destination.x,mapBounds.min.x+insetX,mapBounds.max.x-insetX);
            destination.z = ClampMovement(focus.z,destination.z,mapBounds.min.z+insetZ,mapBounds.max.z-insetZ);
            movement = new Vector3(destination.x - focus.x, 0f, destination.z - focus.z);
        }
        transform.position += movement;
    }
    private static float ClampMovement(float current,float desired,float min,float max)
    {
        return Mathf.Clamp(desired,Mathf.Min(current,min),Mathf.Max(current,max));
    }
    private void ApplyZoom(float dt)
    {
        float next=Mathf.Lerp(zoom,targetZoom,1-Mathf.Exp(-12f*dt));
        if(Mathf.Abs(next-zoom)<.000001f)return;
        Vector3 anchor=default;
        bool anchored=zoomAtPointer&&TryGroundPoint(zoomPointer,out anchor);
        if(view.orthographic)view.orthographicSize=initialSize*next;
        else
        {
            var ground=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));
            var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(!ground.Raycast(ray,out float distance))return;
            Vector3 focus=ray.GetPoint(distance);
            transform.position=focus+(transform.position-focus)*(next/zoom);
        }
        zoom=next;
        if(anchored&&TryGroundPoint(zoomPointer,out var after))MoveGround(anchor-after);
    }
}
