Shader "Tower Defense/Flowing River"
{
    Properties
    {
        [Toggle] _IslandDisabled ("Disabled island", Float) = 0
        [HideInInspector] _BoardFade ("Board opacity", Float) = 1
        [HideInInspector] _ShoreLocal ("Local shoreline coordinates", Float) = 0
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
        _DeepColor("Deep water", Color) = (0.055,0.31,0.38,1)
        _ShallowColor("Shore turquoise", Color) = (0.20,0.61,0.63,1)
        _RippleColor("Caustic turquoise", Color) = (0.12,0.52,0.60,1)
        _FoamColor("Shore foam", Color) = (0.94,0.98,0.97,1)
        [NoScaleOffset] _NoiseA("Noise A (linear, repeat)", 2D) = "gray" {}
        [NoScaleOffset] _NoiseB("Noise B (linear, repeat)", 2D) = "gray" {}
        _NoiseScaleA("Noise A world scale", Float) = 0.12
        _NoiseScaleB("Noise B world scale", Float) = 0.19
        _FlowA("Noise A direction (XZ)", Vector) = (0.8,-0.6,0,0)
        _FlowB("Noise B direction (XZ)", Vector) = (-0.5,-0.85,0,0)
        _NoiseSpeedA("Noise A speed", Float) = 0.08
        _NoiseSpeedB("Noise B speed", Float) = 0.055
        _Speed("Master flow speed", Float) = 0.35
        _Distortion("Caustic distortion", Range(0,2)) = 0.45
        _RippleScale("Caustic cell density (lower = larger)", Float) = 0.65
        _RippleSpeed("Caustic drift speed", Float) = 0.12
        _RippleStrength("Caustic strength", Range(0,1)) = 0.65
        _CausticWidth("Caustic crest width", Range(0.005,0.2)) = 0.045
        _CausticBody("Caustic broad wave width", Range(0.05,0.6)) = 0.25
        _CausticStretch("Caustic stretch (XZ)", Vector) = (0.8,1.15,0,0)
        _WaveSeparation("Wave separation (0 = connected cells)", Range(0,0.9)) = 0.45
        _WaveCoverage("Wave coverage", Range(0,1)) = 0.8
        _WaveDensity("Small wave count", Range(0.5,4)) = 1.8
        _DirectionVariety("Wave direction variety", Range(0,1)) = 1
        _ShoreBreakup("Coast irregularity", Range(0,1)) = 0.8
        _ShoreWidth("Turquoise shore width (world units)", Range(0.01,1.5)) = 0.28
        _ShoreStrength("Turquoise shore strength", Range(0,1)) = 0.3
        _FoamWidth("Foam width (world units)", Range(0.01,1)) = 0.055
        _FoamSoftness("Foam edge softness (world units)", Range(0.005,0.2)) = 0.02
        _FoamDistortion("Foam distortion (world units)", Range(0,0.25)) = 0.055
        _FoamCoverage("Foam coverage", Range(0,1)) = 0.65
        _FoamOpacity("Foam opacity", Range(0,1)) = 0.55
        _FoamWaveBands("Broken shore wave bands", Range(0,1)) = 0
        _ShadowStrength("Received shadow strength", Range(0,1)) = 0.28
        [HideInInspector] _ShoreMask("Grid shore distance", 2D) = "white" {}
        [HideInInspector] _ShoreBounds("Shore world bounds", Vector) = (0,0,1,1)
        [HideInInspector] _ShoreDistanceRange("Shore distance range", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "StylizedWater"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            Cull Back ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_NoiseA); SAMPLER(sampler_NoiseA);
            TEXTURE2D(_NoiseB); SAMPLER(sampler_NoiseB);
            TEXTURE2D(_ShoreMask); SAMPLER(sampler_ShoreMask);
            CBUFFER_START(UnityPerMaterial)
            float _IslandDisabled;
                float _BoardFade;
                float _ShoreLocal;
                float4x4 _ShoreWorldToLocal;
                half4 _DeepColor, _ShallowColor, _RippleColor, _FoamColor;
                float4 _FlowA, _FlowB, _ShoreBounds, _CausticStretch;
                float _NoiseScaleA, _NoiseScaleB, _NoiseSpeedA, _NoiseSpeedB, _Speed;
                float _Distortion, _RippleScale, _RippleSpeed, _RippleStrength;
                float _CausticWidth, _CausticBody, _WaveSeparation, _WaveCoverage;
                float _WaveDensity, _DirectionVariety, _ShoreBreakup;
                float _ShoreWidth, _ShoreStrength, _FoamWidth, _FoamSoftness, _FoamDistortion, _FoamCoverage, _FoamOpacity;
                float _ShadowStrength, _ShoreDistanceRange, _FoamWaveBands;
            CBUFFER_END
            half4 IslandDisabledColour(half4 colour)
            {
                half grey=dot(colour.rgb,half3(.2126,.7152,.0722));
                colour.rgb=lerp(colour.rgb,grey.xxx*.75h,saturate(_IslandDisabled));
                return colour;
            }
            struct Attributes { float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half fog:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            float2 CellHash(float2 cell)
            {
                // Arithmetic hash avoids trigonometric noise and extra texture reads.
                float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.xx+h.yz)*h.zy);
            }
            float CoastNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(CellHash(cell).x,CellHash(cell+float2(1,0)).x,f.x),
                    lerp(CellHash(cell+float2(0,1)).x,CellHash(cell+1).x,f.x),f.y);
            }
            float Wavelets(float2 p)
            {
                float2 cell=floor(p),local=frac(p);
                float result=0;
                [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 offset=float2(x,y),random=CellHash(cell+offset);
                    float2 delta=local-offset-.5-(random-.5)*.25;
                    float2 direction=lerp(float2(.35,.94),CellHash(cell+offset+37)*2-1,_DirectionVariety);
                    direction+=float2(.0001,.0002);
                    direction*=rsqrt(max(dot(direction,direction),.000001));
                    float2 q=float2(dot(delta,float2(direction.y,-direction.x)),dot(delta,direction));
                    // Each cell contains a compact ellipse arc, leaving actual space around it.
                    float2 radius=float2(.32,.21)*lerp(.8,1.15,random.x);
                    float2 ellipse=q/radius;
                    float radial=length(ellipse);
                    float distance=abs(radial-1)*radius.y;
                    float aa=max(fwidth(distance),.002);
                    float crest=1-smoothstep(_CausticWidth*.3,_CausticWidth*.3+aa,distance);
                    float body=1-smoothstep(0,max(.002,_CausticBody*.18),distance);
                    float arc=smoothstep(lerp(-.8,.45,_WaveSeparation),lerp(-.55,.75,_WaveSeparation),ellipse.y/max(radial,.001));
                    float present=smoothstep(1-_WaveCoverage-.05,1-_WaveCoverage+.05,random.y)*step(.001,_WaveCoverage);
                    result=max(result,(crest*.7+body*.3)*arc*present);
                }
                return IslandDisabledColour(result);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input,output); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                // No displacement: time is used only in the fragment shader.
                output.positionWS=TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS=TransformWorldToHClip(output.positionWS);
                output.fog=ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p=input.positionWS.xz;
                float t=_Time.y*_Speed;
                float2 a=SAMPLE_TEXTURE2D(_NoiseA,sampler_NoiseA,p*_NoiseScaleA+_FlowA.xy*t*_NoiseSpeedA).rg;
                float2 b=SAMPLE_TEXTURE2D(_NoiseB,sampler_NoiseB,p*_NoiseScaleB+_FlowB.xy*t*_NoiseSpeedB).rg;
                float2 warp=(a+b-1)*_Distortion;
                float2 cellUV=(p+warp)*_CausticStretch.xy*max(_RippleScale,.001)*_WaveDensity;
                cellUV+=_FlowA.xy*t*_RippleSpeed;
                float caustic=Wavelets(cellUV)*lerp(.7,1,saturate((a.x+b.y)*.5));
                half3 colour=lerp(_DeepColor.rgb,_RippleColor.rgb,saturate(caustic*_RippleStrength));
                float2 shorePosition=_ShoreLocal>.5?mul(_ShoreWorldToLocal,float4(input.positionWS,1)).xz:p;
                float2 shoreUV=(shorePosition-_ShoreBounds.xy)*_ShoreBounds.zw;
                float distance=SAMPLE_TEXTURE2D(_ShoreMask,sampler_ShoreMask,shoreUV).r*_ShoreDistanceRange;
                float inMask=step(0,shoreUV.x)*step(shoreUV.x,1)*step(0,shoreUV.y)*step(shoreUV.y,1);
                float coast=CoastNoise(p*3.2+warp*.3);
                float shoreWidth=_ShoreWidth*lerp(1,lerp(.35,1,coast),_ShoreBreakup);
                float shore=(1-smoothstep(0,max(shoreWidth,.001),distance))*inMask;
                shore*=lerp(1,lerp(.35,.85,coast),_ShoreBreakup);
                colour=lerp(colour,_ShallowColor.rgb,shore*_ShoreStrength);
                float foamDistance=distance+(coast*2-1)*_FoamDistortion;
                float edgeAA=max(fwidth(foamDistance),_FoamSoftness);
                float foam=(1-smoothstep(_FoamWidth-edgeAA,_FoamWidth+edgeAA,foamDistance));
                // Gate by the undistorted land-distance mask: noise cannot create foam in open water.
                foam*=1-smoothstep(_FoamWidth+_FoamDistortion,_FoamWidth+_FoamDistortion+.04,distance);
                float breakup=smoothstep(1-_FoamCoverage-.1,1-_FoamCoverage+.1,lerp((a.x+b.y)*.5,coast,_ShoreBreakup));
                foam*=breakup*inMask*_FoamOpacity*step(.001,_FoamCoverage);
                if(_FoamWaveBands>0)
                {
                    float coastPhase=p.x*1.1+p.y*.8+coast*2-t*.25;
                    float bandCentre=.16+sin(coastPhase)*.045;
                    float bandDistance=abs(distance-bandCentre);
                    float bandAA=max(fwidth(bandDistance),.012);
                    float band=1-smoothstep(.018,.035+bandAA,bandDistance);
                    float bandBreak=smoothstep(.35,.65,CoastNoise(p*2.3+warp*.25+19));
                    band*=bandBreak*inMask*_FoamOpacity*_FoamWaveBands;
                    foam=max(foam,band*.7);
                }
                colour=lerp(colour,_FoamColor.rgb,saturate(foam));
                Light sun=GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                colour*=lerp(1-_ShadowStrength,1,sun.shadowAttenuation);
                return IslandDisabledColour(half4(MixFog(colour,input.fog),_BoardFade));
            }
            ENDHLSL
        }
    }
}
