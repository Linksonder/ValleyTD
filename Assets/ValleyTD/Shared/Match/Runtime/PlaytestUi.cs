using UnityEngine;
using UnityEngine.UI;

public static class PlaytestUi
{
    public static bool IsTyping
    {
        get
        {
            var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            return selected!=null&&(selected.GetComponent<UnityEngine.UI.InputField>()!=null||selected.GetComponent("TMP_InputField")!=null);
        }
    }
    public static int ShopSlotHotkey()
    {
        if(!Application.isFocused||IsTyping)return -1;
#if ENABLE_INPUT_SYSTEM
        var keyboard=UnityEngine.InputSystem.Keyboard.current;if(keyboard==null)return -1;
        if(keyboard.digit1Key.wasPressedThisFrame||keyboard.numpad1Key.wasPressedThisFrame)return 0;
        if(keyboard.digit2Key.wasPressedThisFrame||keyboard.numpad2Key.wasPressedThisFrame)return 1;
        if(keyboard.digit3Key.wasPressedThisFrame||keyboard.numpad3Key.wasPressedThisFrame)return 2;
        if(keyboard.digit4Key.wasPressedThisFrame||keyboard.numpad4Key.wasPressedThisFrame)return 3;
        if(keyboard.digit5Key.wasPressedThisFrame||keyboard.numpad5Key.wasPressedThisFrame)return 4;
#else
        if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))return 0;
        if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))return 1;
        if(Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3))return 2;
        if(Input.GetKeyDown(KeyCode.Alpha4)||Input.GetKeyDown(KeyCode.Keypad4))return 3;
        if(Input.GetKeyDown(KeyCode.Alpha5)||Input.GetKeyDown(KeyCode.Keypad5))return 4;
#endif
        return -1;
    }
    public static readonly Color Gold=new Color(.76f,.56f,.27f,.8f);
    private static Sprite rounded;
    private static Texture2D menu,button,menuHover,menuPressed,menuField,menuSky,menuVignette,menuStone;
    private static GUIStyle stoneFrame;
    private static Texture2D Texture(Color fill,bool border)
    {
        const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);t.hideFlags=HideFlags.HideAndDontSave;
        var pixels=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float dx=Mathf.Max(10-x,x-53),dy=Mathf.Max(10-y,y-53);
            float distance=Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy));
            bool edge=x<2||y<2||x>61||y>61||distance>8;
            pixels[y*n+x]=distance>10?Color.clear:border&&edge?Gold:fill;
        }
        t.SetPixels(pixels);t.Apply();return t;
    }
    private static Sprite cleanShopSurface,cleanShopTabs;
    private static Font softFont;
    public static Font SoftFont => softFont!=null?softFont:(softFont=Resources.Load<Font>("BarlowSemiCondensed-Regular"));
    public static void CleanShopSurface(Image image,bool tabs=false)
    {
        var border=image.GetComponent<FantasyPanelBorder>();if(border!=null)border.enabled=false;
        var sprite=tabs?cleanShopTabs:cleanShopSurface;
        if(sprite==null)
        {
            const int w=128,h=48;var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Clean shop surface",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float alpha;
                if(tabs){float shoulder=10*Mathf.SmoothStep(0,1,(y+.5f)/h);float corner=4*(1-Mathf.Sqrt(Mathf.Clamp01(1-Mathf.Pow(Mathf.Max(0,(y+.5f-(h-4))/4),2))));alpha=Mathf.Clamp01((Mathf.Min(x+.5f,w-x-.5f)-shoulder-corner)/1.5f);}
                else
                {
                    float dx=Mathf.Max(8-x-.5f,x+.5f-(w-8)),dy=Mathf.Max(8-y-.5f,y+.5f-(h-8));
                    alpha=Mathf.Clamp01(8-Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy)));
                }
                pixels[y*w+x]=new Color(1,1,1,alpha);
            }
            texture.SetPixels(pixels);texture.Apply();
            sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10));sprite.hideFlags=HideFlags.HideAndDontSave;
            if(tabs)cleanShopTabs=sprite;else cleanShopSurface=sprite;
        }
        image.sprite=sprite;image.type=tabs?Image.Type.Simple:Image.Type.Sliced;
    }
    private static Sprite shopContour,shopContourLines;
    public static void ShapeShopBody(Image image)
    {
        CleanShopSurface(image);
        if(shopContour==null)
        {
            const int w=730,h=92;
            var fill=new Texture2D(w,h,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
            var lines=new Texture2D(w,h,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
            var body=new Color[w*h];var edge=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float end=Mathf.Abs((x+.5f-w*.5f)/(w*.5f));
                float inset=7*Mathf.SmoothStep(0,1,end*end);
                float dx=Mathf.Max(12-x-.5f,x+.5f-(w-12));
                float dy=Mathf.Max(inset+12-y-.5f,y+.5f-(h-inset-12));
                float distance=Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy));
                float alpha=Mathf.Clamp01(12-distance);
                body[y*w+x]=new Color(1,1,1,alpha);
                float rim=Mathf.Clamp01(1.6f-Mathf.Abs(distance-10.5f));
                edge[y*w+x]=new Color(1,1,1,rim*alpha);
            }
            fill.SetPixels(body);fill.Apply();lines.SetPixels(edge);lines.Apply();
            shopContour=Sprite.Create(fill,new Rect(0,0,w,h),Vector2.one*.5f,100);shopContour.hideFlags=HideFlags.HideAndDontSave;
            shopContourLines=Sprite.Create(lines,new Rect(0,0,w,h),Vector2.one*.5f,100);shopContourLines.hideFlags=HideFlags.HideAndDontSave;
        }
        image.sprite=shopContour;image.type=Image.Type.Simple;
        var go=new GameObject("Shop fine edge lines",typeof(RectTransform),typeof(Image));go.transform.SetParent(image.transform,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var highlight=go.GetComponent<Image>();highlight.sprite=shopContourLines;highlight.color=new Color(1,.9f,.61f,.42f);highlight.raycastTarget=false;
    }
    public static void Frame(Image image)
    {
        if(image.color.a<.1f)return;
        string name=image.gameObject.name.ToLowerInvariant();
        // Portraits, progress fills and icon geometry are content, rather than panel frames.
        if(name.Contains("portrait")||name.Contains(" fill")||name.Contains("track")||name.Contains("shackle")||name.Contains("lock hole")||name.Contains("lock body")||name=="time remaining")return;
        if(rounded==null)
        {
            const int size=256;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Chamfered UI surface",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float corner=Mathf.Min(x,size-1-x)+Mathf.Min(y,size-1-y);
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01((corner-30)/4f));
            }
            texture.SetPixels(pixels);texture.Apply();
            rounded=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,400,0,SpriteMeshType.FullRect,new Vector4(48,48,48,48));
            rounded.name="Chamfered UI surface";rounded.hideFlags=HideFlags.HideAndDontSave;
        }
        image.sprite=rounded;image.type=Image.Type.Sliced;
        if(image.GetComponent<FantasyPanelBorder>()==null)image.gameObject.AddComponent<FantasyPanelBorder>();
    }
    public static void Menu(GUIStyle panel,GUIStyle action,GUIStyle field)
    {
        panel.font=action.font=field.font=SoftFont;
        if(menu==null)menu=Texture(new Color(.045f,.065f,.075f,.98f),true);
        if(button==null)button=Texture(new Color(.16f,.25f,.24f),true);
        if(menuHover==null)menuHover=Texture(new Color(.24f,.35f,.29f),true);
        if(menuPressed==null)menuPressed=Texture(new Color(.12f,.20f,.18f),true);
        if(menuField==null)menuField=Texture(new Color(.055f,.12f,.13f),true);
        panel.normal.background=menu;panel.border=new RectOffset(12,12,12,12);panel.padding=new RectOffset(24,24,20,20);
        foreach(var state in new[]{action.normal,action.hover,action.active}){state.background=button;state.textColor=new Color(1,.87f,.6f);}
        action.hover.background=action.focused.background=menuHover;action.focused.textColor=new Color(1,.93f,.71f);action.active.background=menuPressed;
        action.border=new RectOffset(12,12,12,12);action.margin=new RectOffset(0,0,3,3);
        action.padding=new RectOffset(14,14,6,6);
        foreach(var state in new[]{field.normal,field.hover,field.active,field.focused}){state.background=menuField;state.textColor=new Color(.95f,.93f,.83f);}
        field.focused.background=menuPressed;
        field.border=new RectOffset(12,12,12,12);field.padding=new RectOffset(10,10,4,4);
        field.clipping=TextClipping.Clip;field.wordWrap=false;field.alignment=TextAnchor.MiddleLeft;
        GUI.skin.settings.cursorColor=new Color(1,.9f,.6f);GUI.skin.settings.selectionColor=new Color(.3f,.5f,.6f,.7f);
    }
    public static void MenuBackdrop(Rect rect)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(menuSky==null)menuSky=Resources.Load<Texture2D>("Atmosphere/FloatingIslandSky");
        var old=GUI.color;
        GUI.color=new Color(.38f,.62f,.60f);GUI.DrawTexture(rect,menuSky!=null?menuSky:Texture2D.whiteTexture,ScaleMode.ScaleAndCrop);
        GUI.color=new Color(.015f,.065f,.07f,.42f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        if(menuVignette==null)
        {
            const int size=64;menuVignette=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float radius=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;
                pixels[y*size+x]=new Color(.01f,.025f,.03f,Mathf.SmoothStep(0,.8f,Mathf.Clamp01(radius*.8f)));
            }
            menuVignette.SetPixels(pixels);menuVignette.Apply();
        }
        GUI.color=Color.white;GUI.DrawTexture(rect,menuVignette);GUI.color=old;
    }
    public static void MenuFrame(Rect rect)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(stoneFrame==null)
        {
            const int size=128;menuStone=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int dx=Mathf.Min(x,size-1-x),dy=Mathf.Min(y,size-1-y);
                bool outside=dx+dy<18;
                bool rim=dx<7||dy<7||dx+dy<29;
                float facet=((x/11+y/17)%3)*.035f;
                pixels[y*size+x]=outside?Color.clear:rim?new Color(.27f+facet,.31f+facet,.29f+facet,1):new Color(.035f,.09f,.095f,.98f);
            }
            menuStone.SetPixels(pixels);menuStone.Apply();
            stoneFrame=new GUIStyle{border=new RectOffset(32,32,32,32)};stoneFrame.normal.background=menuStone;
        }
        stoneFrame.Draw(rect,GUIContent.none,false,false,false,false);
        MenuRule(new Rect(rect.x+115,rect.y+9,rect.width-230,1),.7f);
        MenuRule(new Rect(rect.x+115,rect.yMax-10,rect.width-230,1),.7f);
        MenuDiamond(new Vector2(rect.center.x,rect.y+9),9);
        MenuDiamond(new Vector2(rect.center.x,rect.yMax-10),7);
    }
    public static void MenuRule(Rect rect,float alpha=1)
    {
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.color;GUI.color=new Color(.92f,.69f,.32f,alpha);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
    }
    public static void MenuDiamond(Vector2 centre,float size)
    {
        if(Event.current.type!=EventType.Repaint)return;
        var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(45,centre);
        MenuRule(new Rect(centre.x-size*.5f,centre.y-size*.5f,size,size));GUI.matrix=matrix;
    }
}

/// <summary>Resolution-independent bronze bevels on the existing UI surface and hit target.</summary>
public sealed class FantasyPanelBorder : BaseMeshEffect
{
    public override void ModifyMesh(VertexHelper mesh)
    {
        if(!IsActive()||graphic==null)return;
        var rect=graphic.rectTransform.rect;
        float scale=Mathf.Min(1,Mathf.Min(rect.width,rect.height)/44f);
        if(scale<=0)return;
        float alpha=graphic.color.a;
        // Keep trim independent of button/background tint, so bronze stays warm on blue panels.
        Ring(mesh,rect,0,1.2f*scale,8*scale,new Color(.30f,.23f,.16f,alpha),new Color(.16f,.12f,.10f,alpha),0);
        Ring(mesh,rect,1.2f*scale,3.2f*scale,8*scale,new Color(.72f,.55f,.34f,alpha),new Color(.36f,.25f,.18f,alpha));
        Ring(mesh,rect,3.2f*scale,4.4f*scale,8*scale,new Color(.17f,.15f,.14f,alpha),new Color(.11f,.10f,.10f,alpha));
    }
    private static Vector2[] Corners(Rect rect,float inset,float cut)
    {
        float left=rect.xMin+inset,right=rect.xMax-inset,bottom=rect.yMin+inset,top=rect.yMax-inset;
        float bevel=Mathf.Clamp(cut-inset*.35f,0,Mathf.Min(right-left,top-bottom)*.4f);
        return new[]{new Vector2(left+bevel,top),new Vector2(right-bevel,top),new Vector2(right,top-bevel),new Vector2(right,bottom+bevel),
            new Vector2(right-bevel,bottom),new Vector2(left+bevel,bottom),new Vector2(left,bottom+bevel),new Vector2(left,top-bevel)};
    }
    private static void Ring(VertexHelper mesh,Rect rect,float outside,float inside,float cut,Color light,Color shade,float outerAlpha=1)
    {
        var outer=Corners(rect,outside,cut);var inner=Corners(rect,inside,cut);
        // Sprite UVs remain in the opaque central patch of the shared white surface.
        var uv=new Vector2(.5f,.5f);
        for(int edge=0;edge<8;edge++)
        {
            int next=(edge+1)%8,index=mesh.currentVertCount;
            Color tint=Color.Lerp(shade,light,edge==0?1:edge==7?.9f:edge==6?.7f:edge==1?.7f:edge==4?.1f:.3f);
            var outerTint=tint;outerTint.a*=outerAlpha;
            mesh.AddVert(outer[edge],outerTint,uv);mesh.AddVert(outer[next],outerTint,uv);
            mesh.AddVert(inner[next],tint,uv);mesh.AddVert(inner[edge],tint,uv);
            mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
        }
    }
}

// Simple vector marks stay legible without relying on platform emoji fonts.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PortalMark : Graphic
{
    public int kind; // 0 arrow, 1 sword, 2 shield
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;
        System.Action<Vector2,Vector2,Vector2> triangle=(a,b,c)=>{int n=vh.currentVertCount;vh.AddVert(new Vector3(r.x+a.x*r.width,r.y+a.y*r.height),color,Vector2.zero);vh.AddVert(new Vector3(r.x+b.x*r.width,r.y+b.y*r.height),color,Vector2.zero);vh.AddVert(new Vector3(r.x+c.x*r.width,r.y+c.y*r.height),color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);};
        if(kind==2){triangle(new Vector2(.15f,.9f),new Vector2(.85f,.9f),new Vector2(.5f,.08f));triangle(new Vector2(.15f,.9f),new Vector2(.15f,.4f),new Vector2(.5f,.08f));triangle(new Vector2(.85f,.9f),new Vector2(.85f,.4f),new Vector2(.5f,.08f));}
        else if(kind==1){triangle(new Vector2(.35f,.2f),new Vector2(.65f,.2f),new Vector2(.5f,1));triangle(new Vector2(.1f,.3f),new Vector2(.9f,.3f),new Vector2(.5f,.46f));triangle(new Vector2(.4f,0),new Vector2(.6f,0),new Vector2(.5f,.4f));}
        else {triangle(new Vector2(.38f,1),new Vector2(.62f,1),new Vector2(.5f,.12f));triangle(new Vector2(.12f,.34f),new Vector2(.88f,.34f),new Vector2(.5f,0));}
    }
}

public enum HudIconKind { Attack, Boss, Gift, Portal, Star, Paw, Crystal, Mushroom, Bag, Refresh, Coin, World, ChevronLeft, ChevronRight, Build, Hexagon, RemoveHex, Heart, Trash, Direction }

/// <summary>Small runtime vector icons; no dependency on Unity editor-only icon assets.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HudIcon : MaskableGraphic
{
    public HudIconKind Kind;
    public static HudIcon Add(Transform parent,HudIconKind kind,Color colour,float inset=8)
    {
        var go=new GameObject(kind+" icon",typeof(RectTransform),typeof(CanvasRenderer),typeof(HudIcon));go.transform.SetParent(parent,false);
        var icon=go.GetComponent<HudIcon>();icon.Kind=kind;icon.color=colour;icon.raycastTarget=false;
        var r=icon.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;return icon;
    }
    public static Image Portrait(Transform parent,Sprite sprite,float inset=4)
    {
        var go=new GameObject("Portrait icon",typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
        var icon=go.GetComponent<Image>();icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
        var r=icon.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;return icon;
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        switch(Kind)
        {
            case HudIconKind.Direction:
                Ring(vh,.5f,.5f,.36f,.055f,40,340);
                Polygon(vh,new Vector2(.72f,.89f),new Vector2(.95f,.71f),new Vector2(.69f,.67f));break;
            case HudIconKind.Trash:
                Box(vh,.18f,.76f,.82f,.83f);Box(vh,.38f,.84f,.62f,.91f);
                Box(vh,.24f,.16f,.30f,.72f);Box(vh,.70f,.16f,.76f,.72f);Box(vh,.24f,.12f,.76f,.18f);
                Box(vh,.41f,.25f,.46f,.65f);Box(vh,.55f,.25f,.60f,.65f);break;
            case HudIconKind.Heart:
                Polygon(vh,new Vector2(.5f,.08f),new Vector2(.08f,.52f),new Vector2(.06f,.76f),new Vector2(.22f,.93f),new Vector2(.4f,.93f),new Vector2(.5f,.80f),new Vector2(.6f,.93f),new Vector2(.78f,.93f),new Vector2(.94f,.76f),new Vector2(.92f,.52f));break;
            case HudIconKind.Hexagon:
            case HudIconKind.RemoveHex:
                var hex=new Vector2[6];for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;hex[i]=new Vector2(.5f,.5f)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.45f;}
                if(Kind==HudIconKind.Hexagon)SmoothHex(vh,hex);
                else
                {
                    for(int i=0;i<6;i++){int next=(i+1)%6;Polygon(vh,hex[i],hex[next],Vector2.Lerp(new Vector2(.5f,.5f),hex[next],.72f),Vector2.Lerp(new Vector2(.5f,.5f),hex[i],.72f));}
                    Box(vh,.27f,.45f,.73f,.55f);
                }
                break;
            case HudIconKind.Star:
                var star=new Vector2[10];for(int i=0;i<10;i++){float a=(90+i*36)*Mathf.Deg2Rad;star[i]=new Vector2(.5f,.5f)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(i%2==0?.46f:.2f);}Polygon(vh,star);break;
            case HudIconKind.Paw:
                Circle(vh,.5f,.32f,.25f,.22f);Circle(vh,.16f,.6f,.12f,.15f);Circle(vh,.38f,.78f,.12f,.15f);Circle(vh,.64f,.78f,.12f,.15f);Circle(vh,.85f,.6f,.12f,.15f);break;
            case HudIconKind.Crystal:
                Polygon(vh,new Vector2(.5f,.98f),new Vector2(.9f,.64f),new Vector2(.76f,.22f),new Vector2(.5f,.03f),new Vector2(.23f,.22f),new Vector2(.1f,.64f));break;
            case HudIconKind.Mushroom:
                Box(vh,.39f,.08f,.61f,.48f);Polygon(vh,new Vector2(.04f,.48f),new Vector2(.12f,.73f),new Vector2(.32f,.91f),new Vector2(.5f,.97f),new Vector2(.72f,.91f),new Vector2(.9f,.73f),new Vector2(.97f,.48f));break;
            case HudIconKind.Gift:
                Box(vh,.08f,.08f,.43f,.64f);Box(vh,.57f,.08f,.92f,.64f);Box(vh,.02f,.69f,.43f,.81f);Box(vh,.57f,.69f,.98f,.81f);
                Polygon(vh,new Vector2(.5f,.82f),new Vector2(.18f,.99f),new Vector2(.12f,.86f));Polygon(vh,new Vector2(.5f,.82f),new Vector2(.82f,.99f),new Vector2(.88f,.86f));break;
            case HudIconKind.Bag:
                Box(vh,.18f,.08f,.82f,.7f);Box(vh,.29f,.65f,.39f,.92f);Box(vh,.61f,.65f,.71f,.92f);Box(vh,.29f,.85f,.71f,.96f);break;
            case HudIconKind.Portal:
            case HudIconKind.World:
                Ring(vh,.5f,.5f,.43f,.07f,0,360);if(Kind==HudIconKind.World){Box(vh,.46f,.08f,.54f,.92f);Box(vh,.1f,.46f,.9f,.54f);}else Ring(vh,.5f,.5f,.24f,.05f,30,300);break;
            case HudIconKind.Refresh:
                Ring(vh,.5f,.5f,.37f,.065f,35,185);Ring(vh,.5f,.5f,.37f,.065f,215,365);
                Polygon(vh,new Vector2(.12f,.32f),new Vector2(.09f,.59f),new Vector2(.33f,.43f));
                Polygon(vh,new Vector2(.88f,.68f),new Vector2(.91f,.41f),new Vector2(.67f,.57f));break;
            case HudIconKind.Coin: Circle(vh,.5f,.5f,.42f,.42f);break;
            case HudIconKind.Boss:
                Polygon(vh,new Vector2(.12f,.24f),new Vector2(.04f,.85f),new Vector2(.3f,.61f),new Vector2(.5f,.98f),new Vector2(.7f,.61f),new Vector2(.96f,.85f),new Vector2(.88f,.24f));Box(vh,.15f,.08f,.85f,.17f);break;
            case HudIconKind.ChevronLeft:
            case HudIconKind.ChevronRight:
                float sign=Kind==HudIconKind.ChevronLeft?-1:1;
                Polygon(vh,new Vector2(.5f+sign*.3f,.5f),new Vector2(.5f-sign*.22f,.88f),new Vector2(.5f-sign*.22f,.12f));break;
            case HudIconKind.Build:
                Box(vh,.2f,.12f,.8f,.76f);Box(vh,.13f,.72f,.33f,.95f);Box(vh,.4f,.72f,.6f,.95f);Box(vh,.67f,.72f,.87f,.95f);break;
            default:
                Polygon(vh,new Vector2(.18f,.08f),new Vector2(.08f,.18f),new Vector2(.7f,.8f),new Vector2(.97f,.97f),new Vector2(.8f,.7f));
                Polygon(vh,new Vector2(.17f,.4f),new Vector2(.28f,.51f),new Vector2(.51f,.28f),new Vector2(.4f,.17f));break;
        }
    }
    void Box(VertexHelper vh,float x,float y,float right,float top)=>Polygon(vh,new Vector2(x,y),new Vector2(right,y),new Vector2(right,top),new Vector2(x,top));
    void Circle(VertexHelper vh,float x,float y,float rx,float ry)
    {
        var p=new Vector2[20];for(int i=0;i<p.Length;i++){float a=i*Mathf.PI*2/p.Length;p[i]=new Vector2(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry);}Polygon(vh,p);
    }
    void Ring(VertexHelper vh,float x,float y,float radius,float width,float start,float end)
    {
        for(int i=0;i<28;i++){float a=Mathf.Lerp(start,end,i/28f)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/28f)*Mathf.Deg2Rad;
            Polygon(vh,new Vector2(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius),new Vector2(x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius),new Vector2(x+Mathf.Cos(b)*(radius-width),y+Mathf.Sin(b)*(radius-width)),new Vector2(x+Mathf.Cos(a)*(radius-width),y+Mathf.Sin(a)*(radius-width)));}
    }
    void SmoothHex(VertexHelper vh,Vector2[] points)
    {
        var r=rectTransform.rect;int first=vh.currentVertCount;
        float feather=1/Mathf.Max(.01f,canvas!=null?canvas.scaleFactor:1);
        var center=r.center;
        for(int i=0;i<points.Length;i++)
        {
            var p=new Vector2(r.x+points[i].x*r.width,r.y+points[i].y*r.height);
            var direction=(p-center).normalized;
            vh.AddVert(p-direction*feather*.5f,color,Vector2.zero);
            var transparent=color;transparent.a=0;
            vh.AddVert(p+direction*feather*.5f,transparent,Vector2.zero);
        }
        for(int i=1;i<points.Length-1;i++)vh.AddTriangle(first,first+i*2,first+(i+1)*2);
        for(int i=0;i<points.Length;i++)
        {
            int a=first+i*2,b=first+(i+1)%points.Length*2;
            vh.AddTriangle(a,b,b+1);vh.AddTriangle(a,b+1,a+1);
        }
    }
    void Polygon(VertexHelper vh,params Vector2[] points)
    {
        int first=vh.currentVertCount;var r=rectTransform.rect;foreach(var p in points)vh.AddVert(new Vector3(r.x+p.x*r.width,r.y+p.y*r.height),color,Vector2.zero);
        for(int i=1;i<points.Length-1;i++)vh.AddTriangle(first,first+i,first+i+1);
    }
}

/// <summary>Ring territory with a matching wedge-shaped click target.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PortalMinimapSector : MaskableGraphic
{
    public int Slot;
    public float Health=1;
    public bool Selected;
    public float Angle=>270-(5-Slot)*60;
    public override bool Raycast(Vector2 point,Camera camera)
    {
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,point,camera,out var p))return false;
        float radius=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f;
        return p.magnitude>radius*.42f&&p.magnitude<radius*.96f&&Mathf.Abs(Mathf.DeltaAngle(Angle,Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg))<28;
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();float radius=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f;
        Band(vh,radius*.46f,radius*.88f,Angle-27,Angle+27,color);
        Band(vh,radius*.9f,radius*.95f,Angle-27,Angle-27+54*Mathf.Clamp01(Health),new Color(.35f,.9f,.55f));
        if(Selected)Band(vh,radius*.42f,radius*.46f,Angle-27,Angle+27,new Color(1,.85f,.35f));
    }
    void Band(VertexHelper vh,float inner,float outer,float start,float end,Color tint)
    {
        for(int i=0;i<12;i++)
        {
            float a=Mathf.Lerp(start,end,i/12f)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/12f)*Mathf.Deg2Rad;int n=vh.currentVertCount;
            foreach(var p in new[]{new Vector2(Mathf.Cos(a)*inner,Mathf.Sin(a)*inner),new Vector2(Mathf.Cos(a)*outer,Mathf.Sin(a)*outer),new Vector2(Mathf.Cos(b)*outer,Mathf.Sin(b)*outer),new Vector2(Mathf.Cos(b)*inner,Mathf.Sin(b)*inner)})vh.AddVert(p,tint,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}

/// <summary>Small faceted islands drawn as UI geometry, without a low-resolution bitmap.</summary>
public sealed class PlayerIslandGraphic : MaskableGraphic
{
    private bool local,selected,eliminated;
    public void SetState(bool own,bool watching,bool gone)
    {
        if(local==own&&selected==watching&&eliminated==gone)return;
        local=own;selected=watching;eliminated=gone;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rim=new[]{new Vector2(.02f,.55f),new Vector2(.12f,.76f),new Vector2(.32f,.86f),new Vector2(.57f,.87f),new Vector2(.83f,.77f),new Vector2(.98f,.57f),new Vector2(.88f,.28f),new Vector2(.56f,.02f),new Vector2(.24f,.21f)};
        if(local||selected)
        {
            var glow=new Vector2[rim.Length];for(int i=0;i<rim.Length;i++)glow[i]=new Vector2(.5f,.45f)+(rim[i]-new Vector2(.5f,.45f))*1.07f;
            Polygon(mesh,local?new Color(1,.77f,.18f,.9f):new Color(.65f,.85f,1,.8f),glow);
        }
        Polygon(mesh,new Color(.35f,.27f,.19f),rim);
        Polygon(mesh,new Color(.54f,.43f,.29f),new Vector2(.02f,.55f),new Vector2(.24f,.21f),new Vector2(.42f,.34f),new Vector2(.32f,.63f));
        Polygon(mesh,new Color(.43f,.33f,.23f),new Vector2(.32f,.63f),new Vector2(.42f,.34f),new Vector2(.56f,.02f),new Vector2(.68f,.44f));
        Polygon(mesh,new Color(.64f,.51f,.34f),new Vector2(.68f,.44f),new Vector2(.56f,.02f),new Vector2(.88f,.28f),new Vector2(.98f,.57f));
        Polygon(mesh,new Color(.72f,.60f,.38f),new Vector2(.02f,.55f),new Vector2(.12f,.76f),new Vector2(.32f,.86f),new Vector2(.57f,.87f),new Vector2(.83f,.77f),new Vector2(.98f,.57f),new Vector2(.76f,.40f),new Vector2(.28f,.42f));
        Polygon(mesh,eliminated?new Color(.30f,.34f,.23f):new Color(.47f,.60f,.12f),new Vector2(.08f,.59f),new Vector2(.18f,.75f),new Vector2(.37f,.82f),new Vector2(.60f,.83f),new Vector2(.80f,.74f),new Vector2(.92f,.59f),new Vector2(.72f,.46f),new Vector2(.30f,.47f));
        Polygon(mesh,eliminated?new Color(.34f,.37f,.26f):new Color(.64f,.72f,.19f),new Vector2(.12f,.60f),new Vector2(.27f,.73f),new Vector2(.48f,.78f),new Vector2(.57f,.61f),new Vector2(.30f,.49f));
    }
    private void Polygon(VertexHelper mesh,Color tint,params Vector2[] points)
    {
        int first=mesh.currentVertCount;var rect=rectTransform.rect;
        foreach(var p in points)mesh.AddVert(new Vector3(rect.x+p.x*rect.width,rect.y+p.y*rect.height),tint,Vector2.zero);
        for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(first,first+i,first+i+1);
    }
}

/// <summary>Directed gold links follow the actual target table, including reduced player counts.</summary>
public sealed class IslandAttackLinks : MaskableGraphic
{
    private Vector2[] positions;
    private int[] targets;
    public void SetLinks(Vector2[] points,int[] links){positions=points;targets=links;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();if(positions==null||positions.Length<2||targets==null)return;
        Vector2 center=rectTransform.rect.center;
        float radius=0;foreach(var point in positions)radius=Mathf.Max(radius,point.magnitude);
        if(radius<=0)return;
        var gold=new Color(.95f,.78f,.36f,.8f);
        Vector2 previous=center+Vector2.right*radius;
        for(int step=1;step<=96;step++)
        {
            float angle=step*Mathf.PI*2/96;
            Vector2 next=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            Segment(mesh,previous,next,2,gold);previous=next;
        }
        for(int source=0;source<positions.Length;source++)
        {
            int target=targets[source];if(target<0||target>=positions.Length||target==source)continue;
            float angle=Mathf.Atan2(positions[source].y,positions[source].x)+Mathf.PI/positions.Length;
            Vector2 radial=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),tangent=new Vector2(-radial.y,radial.x);
            Vector2 point=center+radial*radius;
            Triangle(mesh,point+tangent*4,point-tangent*3+radial*3,point-tangent*3-radial*3,gold);
        }
    }

    private static void Segment(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
    {
        Vector2 side=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int index=mesh.currentVertCount;
        mesh.AddVert(a-side,tint,Vector2.zero);mesh.AddVert(a+side,tint,Vector2.zero);mesh.AddVert(b+side,tint,Vector2.zero);mesh.AddVert(b-side,tint,Vector2.zero);
        mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
    }
    private static void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        int index=mesh.currentVertCount;mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);mesh.AddTriangle(index,index+1,index+2);
    }
}
/// <summary>Square, vector countdown dial for the free shop reroll.</summary>
public sealed class ShopRefreshDial : MaskableGraphic
{
    private float remaining=1;
    public void SetRemaining(float fraction)
    {
        fraction=Mathf.Clamp01(fraction);if(Mathf.Abs(fraction-remaining)<.0001f)return;
        remaining=fraction;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();Band(mesh,1,new Color(.045f,.06f,.075f));Band(mesh,remaining,new Color(1,.76f,.24f));
    }
    private void Band(VertexHelper mesh,float fraction,Color tint)
    {
        var rect=rectTransform.rect;Vector2 centre=rect.center;float outer=Mathf.Min(rect.width,rect.height)*.48f,inner=outer-7;
        int steps=Mathf.CeilToInt(80*fraction);
        for(int i=0;i<steps;i++)
        {
            float a=(90-360*Mathf.Min(i/80f,fraction))*Mathf.Deg2Rad,b=(90-360*Mathf.Min((i+1)/80f,fraction))*Mathf.Deg2Rad;
            Vector2 first=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),second=new Vector2(Mathf.Cos(b),Mathf.Sin(b));int index=mesh.currentVertCount;
            mesh.AddVert(centre+first*outer,tint,Vector2.zero);mesh.AddVert(centre+second*outer,tint,Vector2.zero);
            mesh.AddVert(centre+second*inner,tint,Vector2.zero);mesh.AddVert(centre+first*inner,tint,Vector2.zero);
            mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
        }
    }
}

/// <summary>Local sound preferences shared by existing sound emitters.</summary>
public static class GameSoundSettings
{
    public static bool MenuOpen {get;set;}
    public static float Master {get=>Get("Master");set{Set("Master",value);AudioListener.volume=Mathf.Clamp01(value);}}
    public static float TowerShots {get=>Get("TowerShots");set=>Set("TowerShots",value);}
    public static float Interface {get=>Get("Interface");set=>Set("Interface",value);}
    public static float RoundCues {get=>Get("RoundCues");set=>Set("RoundCues",value);}
    static float Get(string group)=>Mathf.Clamp01(PlayerPrefs.GetFloat("ValleyTD.Audio."+group,1));
    static void Set(string group,float value)=>PlayerPrefs.SetFloat("ValleyTD.Audio."+group,Mathf.Clamp01(value));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize(){MenuOpen=false;AudioListener.volume=Master;}
    public static void Save()=>PlayerPrefs.Save();
}
