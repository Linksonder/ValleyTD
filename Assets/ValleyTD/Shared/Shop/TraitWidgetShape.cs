using UnityEngine;
using UnityEngine.UI;

// Small code-drawn badge and progress pieces keep the widget crisp at any UI scale.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TraitWidgetShape : MaskableGraphic
{
    public bool Badge;
    public static TraitWidgetShape Add(Transform parent,string label,bool badge,Color colour)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(TraitWidgetShape));
        go.transform.SetParent(parent,false);
        var shape=go.GetComponent<TraitWidgetShape>();shape.Badge=badge;shape.color=colour;shape.raycastTarget=false;
        return shape;
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2[] points=Badge?new[]{new Vector2(.5f,1),new Vector2(1,.75f),new Vector2(.91f,.18f),new Vector2(.26f,0),new Vector2(.03f,.25f),new Vector2(0,.74f)}:
            new[]{new Vector2(0,0),new Vector2(.82f,0),new Vector2(1,1),new Vector2(.18f,1)};
        var rect=rectTransform.rect;
        foreach(var p in points)mesh.AddVert(new Vector3(rect.x+p.x*rect.width,rect.y+p.y*rect.height),color,Vector2.zero);
        for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(0,i,i+1);
        // Inset face leaves a faceted stone rim on the level badge.
        if(!Badge)return;
        int start=points.Length;
        var face=Color.Lerp(color,Color.black,.2f);face.a=color.a;
        foreach(var p in points)
        {
            var inner=Vector2.Lerp(new Vector2(.5f,.5f),p,.8f);
            mesh.AddVert(new Vector3(rect.x+inner.x*rect.width,rect.y+inner.y*rect.height),face,Vector2.zero);
        }
        for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
    }
}
