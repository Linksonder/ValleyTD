Shader "ValleyTD/Pine Tree"
{
    Properties
    {
        [Toggle] _IslandDisabled ("Disabled island", Float) = 0
        _BaseMap("Original tree palette",2D)="white"{}
        _NeedleColor("Needle Colour",Color)=(.19,.36,.13,1)
        _SunlitNeedleColor("Sunlit needle colour",Color)=(.66,.72,.24,1)
        _ShadedNeedleColor("Shaded needle colour",Color)=(.19,.35,.15,1)
        _FoliageLightBlend("Foliage light colour response",Range(0,1))=0
        _FoliagePaletteVariation("Foliage palette variation",Range(0,1))=1
        _FoliageSurfaceBlend("Painted foliage surface",Range(0,1))=0
        _FoliageContrast("Foliage face contrast",Range(0,1))=1
        _BarkTint("Trunk Tint",Color)=(1,1,1,1)
        [HideInInspector] _BaseColor("Base colour",Color)=(1,1,1,1)
        [HideInInspector] _Cutoff("Cutoff",Float)=.5
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _BoardFade("Board opacity",Float)=1
        [HideInInspector] _SrcBlend("Source blend",Float)=1
        [HideInInspector] _DstBlend("Destination blend",Float)=0
        [HideInInspector] _ZWrite("Depth write",Float)=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "PineForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite] Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float _IslandDisabled;
                float4 _BaseMap_ST;
                half4 _NeedleColor,_BarkTint,_BaseColor,_SunlitNeedleColor,_ShadedNeedleColor;
                float _BoardFade,_Cutoff,_FoliageLightBlend,_FoliagePaletteVariation,_FoliageContrast,_FoliageSurfaceBlend;
            CBUFFER_END
            half4 IslandDisabledColour(half4 colour)
            {
                half grey=dot(colour.rgb,half3(.2126,.7152,.0722));
                colour.rgb=lerp(colour.rgb,grey.xxx*.75h,saturate(_IslandDisabled));
                return colour;
            }
            struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;half3 canopyNormalWS:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings Vert(Attributes input)
            {
                Varyings output;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);
                output.positionWS=TransformObjectToWorld(input.positionOS.xyz);output.positionCS=TransformWorldToHClip(output.positionWS);
                // A broad canopy normal reduces tiny face-to-face lighting jumps without changing geometry.
                float radius=max(length(input.positionOS.xz),.001);
                float3 canopyNormal=normalize(float3(input.positionOS.x,radius*.65,input.positionOS.z));
                output.canopyNormalWS=TransformObjectToWorldNormal(canopyNormal);
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);output.uv=TRANSFORM_TEX(input.uv,_BaseMap);output.fog=ComputeFogFactor(output.positionCS.z);return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb;
                // The pack's UV palette separates green foliage from brown wood.
                half foliage=smoothstep(.01,.04,original.g-max(original.r,original.b));
                half variation=lerp(1,lerp(.7,1.15,saturate(Luminance(original)*1.5)),_FoliagePaletteVariation);
                half3 colour=lerp(original*_BarkTint.rgb,_NeedleColor.rgb*variation,foliage);
                half3 normal=NormalizeNormalPerPixel(input.normalWS);Light sun=GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half facing=saturate(dot(normal,sun.direction));
                facing=lerp(.5,facing,lerp(1,_FoliageContrast,foliage));
                // Shift foliage hue on sun-facing facets while retaining real cast shadows.
                half exposure=smoothstep(.12,.85,facing)*sun.shadowAttenuation;
                half3 needle=lerp(_ShadedNeedleColor.rgb,_SunlitNeedleColor.rgb,exposure)*variation;
                colour=lerp(colour,needle,foliage*_FoliageLightBlend);
                half3 lighting=SampleSH(normal)+sun.color*(facing*sun.shadowAttenuation);
                half3 canopyNormal=normalize(lerp(normal,NormalizeNormalPerPixel(input.canopyNormalWS),.85));
                // Separate the broad lit side from the shaded side more decisively.
                half sideLight=dot(normalize(float3(canopyNormal.x,0,canopyNormal.z)),normalize(float3(sun.direction.x,0,sun.direction.z)));
                half paintedFacing=smoothstep(-.05,.55,sideLight);
                paintedFacing*=smoothstep(-.15,.45,normal.y);
                half3 painted=lerp(_ShadedNeedleColor.rgb,_SunlitNeedleColor.rgb,paintedFacing);
                painted*=lerp(.60,1,smoothstep(-.2,.35,normal.y));
                painted*=lerp(.6,1,sun.shadowAttenuation);
                half3 shaded=lerp(colour*lighting,painted,foliage*_FoliageSurfaceBlend);
                return IslandDisabledColour(half4(MixFog(shaded,input.fog),_BoardFade));
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
