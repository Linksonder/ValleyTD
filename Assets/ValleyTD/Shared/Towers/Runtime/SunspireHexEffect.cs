using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ValleyTD.Towers.Behaviors;

/// <summary>Radiant ground markings driven by illumination state, without affecting combat or model materials.</summary>
public sealed class SunspireHexEffect : IDisposable
{
    sealed class View
    {
        public GameObject root;
        public MeshRenderer ground;
        public ParticleSystem sparkles;
        public readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        public float age,remaining;
        public bool seen;
    }
    readonly Dictionary<HexTile,View> views=new Dictionary<HexTile,View>();
    readonly Material groundMaterial,sparkleMaterial;
    readonly Mesh quad;

    public SunspireHexEffect()
    {
        var groundShader=Resources.Load<Shader>("SunspireRadiantHex");
        var sparkleShader=Resources.Load<Shader>("SunspireSparkle");
        if(groundShader!=null)groundMaterial=new Material(groundShader){name="Sunspire radiant ground",enableInstancing=true};
        if(sparkleShader!=null)sparkleMaterial=new Material(sparkleShader){name="Sunspire soft sparkles"};
        quad=new Mesh{name="Sunspire ground effect quad"};
        quad.vertices=new[]{new Vector3(-1.06f,0,-1.06f),new Vector3(-1.06f,0,1.06f),new Vector3(1.06f,0,1.06f),new Vector3(1.06f,0,-1.06f)};
        quad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        quad.triangles=new[]{0,1,2,0,2,3};quad.RecalculateBounds();
    }

    public void Apply(HexTile[] tiles,IReadOnlyList<IlluminatedHex> patches)
    {
        foreach(var view in views.Values)view.seen=false;
        if(tiles!=null&&patches!=null&&groundMaterial!=null)
            foreach(var patch in patches)
            {
                if(patch.cell<0||patch.cell>=tiles.Length||patch.remaining<=0)continue;
                var tile=tiles[patch.cell];if(tile==null)continue;
                if(!views.TryGetValue(tile,out var view)){view=Create(tile);views.Add(tile,view);}
                if(!view.root.activeSelf)
                {
                    view.age=0;view.root.SetActive(true);
                    view.sparkles?.Play(true);
                }
                view.seen=true;view.remaining=patch.remaining;
                view.root.transform.localPosition=Vector3.up*(tile.SurfaceHeight+.035f);
            }
        foreach(var view in views.Values)if(!view.seen&&view.root!=null&&view.root.activeSelf)
        {
            view.sparkles?.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            view.root.SetActive(false);
        }
    }

    View Create(HexTile tile)
    {
        var root=new GameObject("Sunspire radiant hex");root.transform.SetParent(tile.transform,false);root.SetActive(false);
        var ground=new GameObject("Golden border and sun",typeof(MeshFilter),typeof(MeshRenderer));ground.transform.SetParent(root.transform,false);
        ground.GetComponent<MeshFilter>().sharedMesh=quad;
        var renderer=ground.GetComponent<MeshRenderer>();renderer.sharedMaterial=groundMaterial;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        var view=new View{root=root,ground=renderer};
        if(sparkleMaterial!=null)
        {
            var particles=new GameObject("Rising sunlight motes");particles.transform.SetParent(root.transform,false);particles.transform.localPosition=Vector3.up*.14f;
            var system=particles.AddComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;main.loop=true;main.playOnAwake=false;main.duration=3;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=40;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.2f,2f);
            main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.065f,.125f);
            main.startColor=new Color(1,.9f,.6f,.95f);
            var emission=system.emission;emission.rateOverTime=16;
            emission.SetBursts(new[]{new ParticleSystem.Burst(0,12)});
            var shape=system.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(1.3f,.01f,1.1f);
            var velocity=system.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.x=new ParticleSystem.MinMaxCurve(-.06f,.06f);velocity.z=new ParticleSystem.MinMaxCurve(-.06f,.06f);
            velocity.y=new ParticleSystem.MinMaxCurve(.35f,.65f);
            var noise=system.noise;noise.enabled=true;noise.strength=.055f;noise.frequency=.65f;noise.scrollSpeed=.25f;noise.quality=ParticleSystemNoiseQuality.Low;
            var color=system.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.08f),new GradientAlphaKey(.85f,.7f),new GradientAlphaKey(0,1)});
            color.color=gradient;
            var particleRenderer=system.GetComponent<ParticleSystemRenderer>();particleRenderer.sharedMaterial=sparkleMaterial;
            particleRenderer.renderMode=ParticleSystemRenderMode.Billboard;
            particleRenderer.shadowCastingMode=ShadowCastingMode.Off;particleRenderer.receiveShadows=false;
            view.sparkles=system;
        }
        return view;
    }

    public void Tick(float dt)
    {
        foreach(var view in views.Values)
        {
            if(view.root==null||!view.root.activeSelf)continue;
            view.age+=dt;view.remaining=Mathf.Max(0,view.remaining-dt);
            float opacity=Mathf.Min(Mathf.Clamp01(view.age/.18f),Mathf.Clamp01(view.remaining/.4f));
            view.properties.SetFloat("_Age",view.age);view.properties.SetFloat("_Opacity",opacity);
            view.ground.SetPropertyBlock(view.properties);
            if(view.remaining<=0)
            {
                view.sparkles?.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                view.root.SetActive(false);
            }
        }
    }

    public void Clear()
    {
        foreach(var view in views.Values)if(view.root!=null)
        {view.sparkles?.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);view.root.SetActive(false);}
    }
    public void Dispose()
    {
        foreach(var view in views.Values)if(view.root!=null)UnityEngine.Object.Destroy(view.root);
        views.Clear();UnityEngine.Object.Destroy(quad);
        if(groundMaterial!=null)UnityEngine.Object.Destroy(groundMaterial);
        if(sparkleMaterial!=null)UnityEngine.Object.Destroy(sparkleMaterial);
    }
}
