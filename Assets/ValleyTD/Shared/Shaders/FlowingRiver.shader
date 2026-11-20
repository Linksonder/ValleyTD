Shader "Tower Defense/Flowing River"
{
    Properties
    {
        _DeepColor("Water", Color) = (0.055,0.31,0.38,1)
        _ShallowColor("Ripples", Color) = (0.20,0.61,0.63,1)
        _FoamColor("Foam", Color) = (0.71,0.88,0.81,1)
        _Speed("Flow Speed", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS:POSITION; float4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float shore:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                float _Speed;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS=TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS=TransformWorldToHClip(output.positionWS);
                output.shore=input.color.r;
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 p=input.positionWS.xz;
                // Increasing phase travels toward negative world Z: downstream to the front of the map.
                float t=_Time.y*_Speed;
                float ripple=sin(p.y*11.0+t*7.0+sin(p.x*4.3)*.8);
                float broad=sin(p.x*3.2+sin(p.y*1.4+t)*.6)*.5+.5;
                half3 colour=lerp(_DeepColor.rgb,_ShallowColor.rgb,.18+broad*.23+ripple*.05);
                float stripes=pow(saturate(sin(p.y*15.0+t*9.0+p.x*2.0)),22.0);
                float broken=smoothstep(.25,.8,sin(p.x*18.0+sin(p.y*2.0+t))*.5+.5);
                float foam=smoothstep(.72,1.0,input.shore)*(.3+.2*sin(p.y*9.0+t*6.0));
                colour=lerp(colour,_FoamColor.rgb,saturate(stripes*broken*.24+foam));
                Light sun=GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                colour*=.72+.28*sun.shadowAttenuation;
                return half4(colour,1);
            }
            ENDHLSL
        }
    }
}
