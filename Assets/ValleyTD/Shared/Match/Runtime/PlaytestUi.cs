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
