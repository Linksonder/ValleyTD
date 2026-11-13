using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Reusable visual beam. Damage is owned by the simulation.</summary>
public sealed class TowerLaserBeam : IDisposable
{
    private readonly GameObject root;
    private readonly LineRenderer outer,core;
    private readonly Material glow,white;
    public TowerLaserBeam(Transform parent)
    {
        root=new GameObject("Runekeeper laser");root.transform.SetParent(parent,false);
        glow=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.08f,.65f,1f)};
        white=new Material(glow){color=new Color(.75f,.98f,1f),renderQueue=glow.renderQueue+1};
        outer=Create("Blue beam",.075f,glow);core=Create("Bright core",.022f,white);Hide();
    }
    private LineRenderer Create(string name,float width,Material material)
    {
        var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(root.transform,false);var line=go.GetComponent<LineRenderer>();
        line.sharedMaterial=material;line.positionCount=2;line.useWorldSpace=true;line.startWidth=line.endWidth=width;line.numCapVertices=3;
        line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;return line;
    }
    public void Show(Vector3 from,Vector3 to)
    {
        if(!root.activeSelf)root.SetActive(true);
        outer.SetPosition(0,from);outer.SetPosition(1,to);core.SetPosition(0,from);core.SetPosition(1,to);
    }
    public void Hide(){if(root!=null&&root.activeSelf)root.SetActive(false);}
    public void Dispose(){if(root!=null)UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(glow);UnityEngine.Object.Destroy(white);}
}
