using UnityEngine;
using UnityEngine.UI;

/// <summary>A native UI image segment, resized with the tree's responsive layout.</summary>
public sealed class TowerTreeLine : MonoBehaviour
{
    public Vector2 From,To;
    public Color color=Color.white;
    private RectTransform stroke;
    private Image image;
    private void Awake()
    {
        var child=new GameObject("Connector Stroke",typeof(RectTransform),typeof(Image));child.transform.SetParent(transform,false);
        stroke=(RectTransform)child.transform;stroke.anchorMin=stroke.anchorMax=new Vector2(.5f,.5f);
        image=child.GetComponent<Image>();image.raycastTarget=false;
    }
    private void LateUpdate()
    {
        var rect=((RectTransform)transform).rect;
        Vector2 a=Vector2.Scale(From-new Vector2(.5f,.5f),rect.size),b=Vector2.Scale(To-new Vector2(.5f,.5f),rect.size),direction=b-a;
        stroke.anchoredPosition=(a+b)*.5f;stroke.sizeDelta=new Vector2(direction.magnitude,3);
        stroke.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);image.color=color;
    }
}
