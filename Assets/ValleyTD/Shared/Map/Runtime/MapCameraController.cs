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
    [SerializeField] private bool wasdKeys = true;
    [SerializeField] private bool mouseEdgeScrolling = true;
    [SerializeField, Range(2f, 64f)] private float edgeSize = 18f;
    [SerializeField, Min(0f), Tooltip("How far the view centre stays inside the outer map edges, in world units.")]
    private float boundaryInset = 0.5f;
    [SerializeField, Range(.1f, .9f)] private float closestZoom = .3f;
    [SerializeField, Range(1f, 3f)] private float furthestZoom = 1.4f;
    [SerializeField, Min(.01f)] private float zoomPerNotch = .12f;
    private float zoom=1f,targetZoom=1f,initialSize;
    private bool threeLevelZoom,presetFocusMoving;
    private bool sceneZoomMode;
    [SerializeField, Tooltip("Use perspective at the closest V2 gameplay zoom; wider views stay orthographic.")]
    private bool perspectiveAtCloseZoom=true;
    [SerializeField, Range(15f,60f)] private float closePerspectiveFieldOfView=28f;
    private float sceneOrthoDistance=50f;
    private float sceneCloseSize,sceneBoardSize;
    private System.Action sceneOverview;
    private bool worldZoom;
    private float worldSize;
    private Vector3 worldFocus;
    private System.Action<int> leaveWorld;
    private System.Func<Vector2,Vector3?> worldScrollTarget;
    private System.Action enterScrollTarget;
    private float zoomVelocity;
    private bool centreWhileZoomingOut;
    private Vector3 zoomOutStartFocus;
    private float zoomOutStartSize;
    public void ShowWorld(float size,Vector3 focus,System.Action<int> leave,System.Func<Vector2,Vector3?> scrollTarget=null,System.Action enterTarget=null)
    {
        worldScrollTarget=scrollTarget;enterScrollTarget=enterTarget;
        centreWhileZoomingOut=false;
        worldZoom=true;worldSize=size;worldFocus=focus;leaveWorld=leave;SetZoomLevel(2);
    }
    public void LeaveWorld(){worldZoom=false;zoomLevel=1;}
    public void AnimateFrom(ViewState state)
    {
        transform.position=state.position;zoom=state.zoom;
        if(view.orthographic)view.orthographicSize=initialSize*zoom;
    }
    private Vector2[] focusHull;
    public bool UsesSceneZoom=>sceneZoomMode;
    public void ConfigureSceneZoom(float closeSize,float boardSize,Vector3 focus,System.Action overview,int level=0)
    {
        ScrollZoomEnabled=true;sceneZoomMode=threeLevelZoom=true;sceneCloseSize=closeSize;sceneBoardSize=boardSize;boardFocus=focus;sceneOverview=overview;
        if(view==null)view=GetComponent<Camera>();
        if(view.orthographic)
        {
            var plane=new Plane(Vector3.up,new Vector3(0,hasBounds?mapBounds.center.y:focus.y,0));var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(plane.Raycast(ray,out float distance))sceneOrthoDistance=Vector3.Distance(transform.position,ray.GetPoint(distance));
        }
        SetZoomLevel(level);
    }
    private int zoomLevel=1;
    private float nextZoomStep;
    private float boardBoundaryReached=-1f;
    private Vector3 boardFocus,ringFocus,presetFocus;
    public int ZoomLevel=>zoomLevel;
    public bool ScrollZoomEnabled {get;set;}=true;
    public bool UsesThreeLevelZoom=>threeLevelZoom;
    public void ConfigureThreeLevelZoom(Vector3 boardCentre,Vector3 ringCentre)
    {
        threeLevelZoom=true;boardFocus=boardCentre;ringFocus=ringCentre;
        closestZoom=8f/initialSize;furthestZoom=46f/initialSize;SetZoomLevel(1);
    }
    public void SetRingOverview(Vector3 boardCentre,Vector3 ringCentre)
    {
        boardFocus=boardCentre;ringFocus=ringCentre;
        if(threeLevelZoom&&zoomLevel==2){presetFocus=ringFocus;presetFocusMoving=true;}
    }
    public void SetZoomLevel(int level)
    {
        if(!threeLevelZoom)return;
        if(sceneZoomMode)
        {
            dragging=false;nextZoomStep=Time.unscaledTime+.18f;
            if(level>=2)
            {
                if(!worldZoom){sceneOverview?.Invoke();return;}
                zoomLevel=2;SetSceneProjection(false);targetZoom=worldSize/initialSize;presetFocus=worldFocus;presetFocusMoving=true;zoomAtPointer=false;return;
            }
            if(worldZoom){worldZoom=false;leaveWorld?.Invoke(level);}
            zoomLevel=1;SetSceneProjection(false);targetZoom=sceneCloseSize/initialSize;boardBoundaryReached=-1f;
            presetFocus=boardFocus-(zoomLevel==1?Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized*4f:Vector3.zero);presetFocusMoving=true;zoomAtPointer=false;return;
        }
        zoomLevel=Mathf.Clamp(level,0,2);
        targetZoom=(zoomLevel==0?8f:zoomLevel==1?19f:46f)/initialSize;
        presetFocus=zoomLevel==2?ringFocus:boardFocus-(zoomLevel==1?Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized*4f:Vector3.zero);presetFocusMoving=true;zoomAtPointer=false;
    }

    private void ScrollScene(float scroll,Vector2 pointer)
    {
        float boundary=sceneBoardSize/initialSize;
        float factor=Mathf.Exp(-Mathf.Clamp(scroll,-4f,4f)*zoomPerNotch*1.5f);
        if(worldZoom)
        {
            Vector3? focus=scroll>0?worldScrollTarget?.Invoke(pointer):null;
            if(scroll>0&&!focus.HasValue)
            {
                targetZoom=Mathf.Max(targetZoom,boundary);return;
            }
            if(focus.HasValue){centreWhileZoomingOut=false;presetFocus=focus.Value;presetFocusMoving=true;zoomAtPointer=false;}
            else if(scroll<0&&!centreWhileZoomingOut)BeginWorldZoomOut();
            float next=targetZoom*factor;
            targetZoom=Mathf.Clamp(next,boundary*.9f,worldSize/initialSize);
            return;
        }
        if(scroll<0&&targetZoom>=boundary*.999f)
        {
            if(boardBoundaryReached<0)boardBoundaryReached=Time.unscaledTime;
            if(Time.unscaledTime-boardBoundaryReached>=.25f&&zoom>=boundary*.97f)
            {
                var previous=CaptureView();sceneOverview?.Invoke();AnimateFrom(previous);
                targetZoom=boundary*1.04f;BeginWorldZoomOut();boardBoundaryReached=-1f;
            }
            return;
        }
        boardBoundaryReached=-1f;
        targetZoom=Mathf.Clamp(targetZoom*factor,sceneCloseSize/initialSize,boundary);
        if(targetZoom>=boundary*.999f)boardBoundaryReached=Time.unscaledTime;
        presetFocusMoving=false;zoomPointer=pointer;zoomAtPointer=true;
    }
    private void BeginWorldZoomOut()
    {
        var plane=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));
        var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(!plane.Raycast(ray,out float distance))return;
        zoomOutStartFocus=ray.GetPoint(distance);zoomOutStartSize=zoom;
        centreWhileZoomingOut=true;presetFocus=zoomOutStartFocus;
        presetFocusMoving=true;zoomAtPointer=false;
    }
    private void SetSceneProjection(bool perspective)
    {
        if(view==null)view=GetComponent<Camera>();
        if(view.orthographic==!perspective)return;
        var plane=new Plane(Vector3.up,new Vector3(0,hasBounds?mapBounds.center.y:boardFocus.y,0));
        var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(!plane.Raycast(ray,out float distance))return;
        Vector3 focus=ray.GetPoint(distance);
        if(perspective)
        {
            // Match the orthographic vertical span at the focus before continuing the zoom.
            float halfHeight=view.orthographicSize;view.fieldOfView=closePerspectiveFieldOfView;view.orthographic=false;
            float cameraDistance=halfHeight/Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad);
            transform.position=focus-transform.forward*cameraDistance;
        }
        else
        {
            view.orthographic=true;view.orthographicSize=initialSize*zoom;
            transform.position=focus-transform.forward*sceneOrthoDistance;
        }
        dragging=false;zoomAtPointer=false;
    }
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
        wasdKeys = mouseEdgeScrolling = true;
        dragging = zoomAtPointer = false;
        RefreshBounds();
    }
    public struct ViewState
    {
        public Vector3 position;
        public float zoom;
    }
    public ViewState CaptureView()=>new ViewState{position=transform.position,zoom=zoom};
    public void FinishZoom()
    {
        var plane=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));
        var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(plane.Raycast(ray,out float distance))transform.position+=Vector3.ProjectOnPlane(presetFocus-ray.GetPoint(distance),Vector3.up);
        RestoreView(new ViewState{position=transform.position,zoom=targetZoom});
        presetFocusMoving=false;zoomVelocity=0;
    }
    public void RestoreView(ViewState state)
    {
        transform.position=state.position;
        zoom=targetZoom=state.zoom;
        if(view.orthographic)view.orthographicSize=initialSize*zoom;
        EnsureSceneClipDistance();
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
        if(sceneZoomMode&&map!=null)BuildFocusHull();
        nextBoundsRefresh = Time.unscaledTime + 0.5f;
    }

    private void Update()
    {
        // A disabled Camera can still have an enabled MonoBehaviour (including old map roots).
        if(GameSoundSettings.MenuOpen||view==null||!view.isActiveAndEnabled){dragging=false;return;}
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
        if(Mouse.current!=null)
        {
            scroll=Mouse.current.scroll.ReadValue().y;
            // Current Input System versions normalize wheel input by default.
            if(InputSystem.settings.scrollDeltaBehavior==InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange&&
                (Application.platform==RuntimePlatform.WindowsEditor||Application.platform==RuntimePlatform.WindowsPlayer))scroll/=120f;
        }
        if(keyboard!=null)resetZoom=keyboard.homeKey.wasPressedThisFrame;
        if (keyboard != null && !typing)
        {
            input.x = (arrowKeys&&keyboard.rightArrowKey.isPressed||wasdKeys&&keyboard.dKey.isPressed ? 1 : 0) - (arrowKeys&&keyboard.leftArrowKey.isPressed||wasdKeys&&keyboard.aKey.isPressed ? 1 : 0);
            input.y = (arrowKeys&&keyboard.upArrowKey.isPressed||wasdKeys&&keyboard.wKey.isPressed ? 1 : 0) - (arrowKeys&&keyboard.downArrowKey.isPressed||wasdKeys&&keyboard.sKey.isPressed ? 1 : 0);
        }
        if (mouseEdgeScrolling && !typing && Mouse.current != null &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Mouse.current.position.ReadValue(), view.pixelRect, edgeSize);
#else
        pointer=Input.mousePosition;
        middleDown=Input.GetMouseButtonDown(2);middleHeld=Input.GetMouseButton(2);
        scroll=Input.mouseScrollDelta.y;
        resetZoom=Input.GetKeyDown(KeyCode.Home);
        if (!typing)
        {
            input.x = (arrowKeys&&Input.GetKey(KeyCode.RightArrow)||wasdKeys&&Input.GetKey(KeyCode.D) ? 1 : 0) - (arrowKeys&&Input.GetKey(KeyCode.LeftArrow)||wasdKeys&&Input.GetKey(KeyCode.A) ? 1 : 0);
            input.y = (arrowKeys&&Input.GetKey(KeyCode.UpArrow)||wasdKeys&&Input.GetKey(KeyCode.W) ? 1 : 0) - (arrowKeys&&Input.GetKey(KeyCode.DownArrow)||wasdKeys&&Input.GetKey(KeyCode.S) ? 1 : 0);
        }
        if (mouseEdgeScrolling && !typing && Input.mousePresent &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            input += GetEdgeInput(Input.mousePosition, view.pixelRect, edgeSize);
#endif
        if(!ScrollZoomEnabled)scroll=0;
        if(resetZoom && !typing){if(threeLevelZoom)SetZoomLevel(2);else{targetZoom=1f;zoomAtPointer=false;}}
        else if(Mathf.Abs(scroll)>.0001f)
        {
        if(sceneZoomMode){ScrollScene(scroll,pointer);}
            else if(threeLevelZoom)
            {
                if(Time.unscaledTime>=nextZoomStep){SetZoomLevel(zoomLevel-(scroll>0?1:-1));nextZoomStep=Time.unscaledTime+.16f;}
            }
            else
            {
                targetZoom=Mathf.Clamp(targetZoom*Mathf.Exp(-Mathf.Clamp(scroll,-4f,4f)*zoomPerNotch),closestZoom,furthestZoom);
                zoomPointer=pointer;zoomAtPointer=true;
            }
        }
        if(middleDown&&!overUI&&view.pixelRect.Contains(pointer)&&(!threeLevelZoom||sceneZoomMode&&!worldZoom||zoomLevel==0))
        {
            dragging=true;previousPointer=pointer;zoomAtPointer=false;
            if(!threeLevelZoom)targetZoom=zoom; // Discrete zoom always finishes at a preset.
            presetFocusMoving=false;
        }
        if(!middleHeld||!view.pixelRect.Contains(pointer))dragging=false;
        if(dragging)
        {
            if(TryGroundPoint(previousPointer,out var before)&&TryGroundPoint(pointer,out var after))MoveGround(before-after);
            previousPointer=pointer;
        }
        // Editor focus changes and slow frames must not turn one input into a large jump.
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
        bool canPan=!threeLevelZoom||zoomLevel<2;
        if(canPan&&input.sqrMagnitude>.001f)presetFocusMoving=false;
        ApplyZoom(dt);
        if(!dragging&&canPan)Pan(input, dt);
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
        if(sceneZoomMode&&zoomLevel>=2)return;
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
            if(sceneZoomMode&&focusHull!=null)
            {
                Vector2 clipped=ClipToHull(new Vector2(destination.x,destination.z));destination.x=clipped.x;destination.z=clipped.y;
            }
            movement = new Vector3(destination.x - focus.x, 0f, destination.z - focus.z);
        }
        transform.position += movement;
    }
    private static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    private void BuildFocusHull()
    {
        var points=new System.Collections.Generic.List<Vector2>();
        foreach(var tile in map.GetComponentsInChildren<HexTile>())points.Add(new Vector2(tile.transform.position.x,tile.transform.position.z));
        points.Sort((a,b)=>a.x!=b.x?a.x.CompareTo(b.x):a.y.CompareTo(b.y));
        var hull=new System.Collections.Generic.List<Vector2>();
        foreach(var point in points){while(hull.Count>=2&&Cross(hull[hull.Count-2],hull[hull.Count-1],point)<=0)hull.RemoveAt(hull.Count-1);hull.Add(point);}
        int lower=hull.Count;
        for(int i=points.Count-2;i>=0;i--){while(hull.Count>lower&&Cross(hull[hull.Count-2],hull[hull.Count-1],points[i])<=0)hull.RemoveAt(hull.Count-1);hull.Add(points[i]);}
        if(hull.Count>1)hull.RemoveAt(hull.Count-1);focusHull=hull.ToArray();
    }
    private Vector2 ClipToHull(Vector2 point)
    {
        if(focusHull.Length<3)return point;bool inside=true;float nearest=float.MaxValue;Vector2 best=point;
        for(int i=0;i<focusHull.Length;i++)
        {
            Vector2 a=focusHull[i],b=focusHull[(i+1)%focusHull.Length];if(Cross(a,b,point)<-.001f)inside=false;
            Vector2 edge=b-a;float t=Mathf.Clamp01(Vector2.Dot(point-a,edge)/Mathf.Max(.00001f,edge.sqrMagnitude));Vector2 candidate=a+edge*t;float distance=(candidate-point).sqrMagnitude;
            if(distance<nearest){nearest=distance;best=candidate;}
        }
        return inside?point:best;
    }
    private static float ClampMovement(float current,float desired,float min,float max)
    {
        return Mathf.Clamp(desired,Mathf.Min(current,min),Mathf.Max(current,max));
    }
    private void EnsureSceneClipDistance()
    {
        if(sceneZoomMode&&view.orthographic)
        {
            // Orthographic size widens the view without moving the camera back.
            // Keep the whole ring in front of the near plane as its visible span grows.
            var plane=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));
            var centreRay=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(plane.Raycast(centreRay,out float distance))
            {
                Vector3 focus=centreRay.GetPoint(distance);
                float span=initialSize*Mathf.Max(zoom,targetZoom)*Mathf.Max(1f,view.aspect);
                float safeDistance=Mathf.Max(sceneOrthoDistance,span*2f+10f);
                transform.position=focus-transform.forward*safeDistance;
                view.farClipPlane=Mathf.Max(view.farClipPlane,safeDistance+span*2f+30f);
            }
        }
    }
    private void ApplyZoom(float dt)
    {
        EnsureSceneClipDistance();
        if(worldZoom&&centreWhileZoomingOut)
        {
            float progress=Mathf.InverseLerp(zoomOutStartSize,worldSize/initialSize,zoom);
            // Centre as the view opens, rather than pulling toward the crystal at entry.
            presetFocus=Vector3.Lerp(zoomOutStartFocus,worldFocus,Mathf.SmoothStep(0f,1f,progress));
            presetFocusMoving=true;
        }
        if(threeLevelZoom&&presetFocusMoving)
        {
            var ground=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));
            var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(ground.Raycast(ray,out float distance))
            {
                Vector3 delta=presetFocus-ray.GetPoint(distance);delta.y=0;
                transform.position+=delta*(1-Mathf.Exp(-8f*dt));
                if(delta.sqrMagnitude<.0001f)presetFocusMoving=false;
            }
        }
        float next=sceneZoomMode?Mathf.SmoothDamp(zoom,targetZoom,ref zoomVelocity,.16f,Mathf.Infinity,dt):Mathf.Lerp(zoom,targetZoom,1-Mathf.Exp(-(threeLevelZoom?8f:12f)*dt));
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
        if(worldZoom&&targetZoom<sceneBoardSize/initialSize&&zoom<=sceneBoardSize/initialSize)
        {
            enterScrollTarget?.Invoke();
            if(!worldZoom)targetZoom=sceneBoardSize/initialSize*.9f;
        }
    }
}
