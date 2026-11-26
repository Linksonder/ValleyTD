using UnityEngine;
using UnityEngine.UI;

public static class PlaytestUi
{
    public static readonly Color Gold=new Color(.76f,.56f,.27f,.8f);
    private static Sprite rounded;
    private static Texture2D menu,button;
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
    public static void Frame(Image image)
    {
        if(image.color.a<.1f)return;
        if(rounded==null)rounded=Sprite.Create(Texture(Color.white,false),new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
        image.sprite=rounded;image.type=Image.Type.Sliced;
        var border=image.gameObject.AddComponent<Outline>();border.effectColor=Gold;border.effectDistance=new Vector2(1,-1);border.useGraphicAlpha=false;
    }
    public static void Menu(GUIStyle panel,GUIStyle action,GUIStyle field)
    {
        if(menu==null)menu=Texture(new Color(.045f,.065f,.075f,.98f),true);
        if(button==null)button=Texture(new Color(.14f,.19f,.20f),true);
        panel.normal.background=menu;panel.border=new RectOffset(12,12,12,12);panel.padding=new RectOffset(24,24,20,20);
        foreach(var state in new[]{action.normal,action.hover,action.active}){state.background=button;state.textColor=new Color(1,.87f,.6f);}
        action.border=new RectOffset(12,12,12,12);action.margin=new RectOffset(0,0,3,3);
        field.normal.background=menu;field.normal.textColor=new Color(.95f,.93f,.83f);field.border=new RectOffset(12,12,12,12);field.padding=new RectOffset(10,10,4,4);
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

public enum HudIconKind { Attack, Boss, Gift, Portal, Star, Paw, Crystal, Mushroom, Bag, Refresh, Coin, World, ChevronLeft, ChevronRight, Build }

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
                Ring(vh,.5f,.5f,.32f,.09f,45,315);Polygon(vh,new Vector2(.88f,.82f),new Vector2(.54f,.84f),new Vector2(.84f,.48f));break;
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
