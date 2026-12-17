Shader "ValleyTD/Stylized Waterfall"
{
    Properties
    {
        [Toggle] _IslandDisabled ("Disabled island", Float) = 0
        _BaseColor("Water",Color)=(.06,.45,.61,1)
        _FoamColor("Foam",Color)=(.84,.96,.94,1)
        _Speed("Flow speed",Float)=1
        _Foam("Foam pool",Float)=0
        _FlowTime("Time",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 colour:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;half4 colour:COLOR; };
            CBUFFER_START(UnityPerMaterial)
            float _IslandDisabled;
                half4 _BaseColor,_FoamColor;
                float _Speed,_Foam,_FlowTime;
            CBUFFER_END
            half4 IslandDisabledColour(half4 colour)
            {
                half grey=dot(colour.rgb,half3(.2126,.7152,.0722));
                colour.rgb=lerp(colour.rgb,grey.xxx*.75h,saturate(_IslandDisabled));
                return colour;
            }
            float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;output.fog=ComputeFogFactor(output.positionCS.z);output.colour=input.colour;return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 uv=input.uv;float time=_FlowTime*_Speed;
                if(_Foam>.5)
                {
                    float2 p=uv*2-1;float radius=length(p);
                    float noise=Noise(p*7-float2(time*.3,time*.5));
                    float rings=sin(radius*31-time*5+noise*3)*.5+.5;
                    float foam=smoothstep(.42,.75,noise+rings*.22);
                    return IslandDisabledColour(half4(MixFog(lerp(_BaseColor.rgb,_FoamColor.rgb,foam)*input.colour.rgb,input.fog),(1-smoothstep(.6,1,radius))*.83*input.colour.a));
                }
                // UV.y increases down the drop; subtracting time carries the streaks downward.
                float streak=Noise(float2(uv.x*24,uv.y*3-time*2));
                float detail=Noise(float2(uv.x*43+7,uv.y*6-time*3.1));
                float white=smoothstep(.54,.82,streak*.7+detail*.3);
                float crest=(1-smoothstep(0,.15,uv.y))*.55;
                float impact=smoothstep(.76,1,uv.y)*.6;
                float edge=smoothstep(0,.045,uv.x)*(1-smoothstep(.955,1,uv.x));
                half3 colour=lerp(_BaseColor.rgb,_FoamColor.rgb,saturate(white+crest+impact));
                return IslandDisabledColour(half4(MixFog(colour,input.fog),edge*.93));
            }
            ENDHLSL
        }
    }
}
