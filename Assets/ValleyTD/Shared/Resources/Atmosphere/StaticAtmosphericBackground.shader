Shader "ValleyTD/Static Atmospheric Background"
{
    Properties
    {
        _MainTex ("Background image", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Brightness ("Brightness", Range(0,2)) = .85
        _Saturation ("Saturation", Range(0,1.5)) = .85
        _Focus ("Crop focus (XY)", Vector) = (.5,.5,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "StaticSky"
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize, _Tint, _Focus;
                float _Brightness, _Saturation;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0; };
            Varyings Vert(uint vertexID:SV_VertexID)
            {
                Varyings output;
                output.positionCS=GetFullScreenTriangleVertexPosition(vertexID);
                // Test against the far plane so only uncovered background pixels are drawn.
                #if UNITY_REVERSED_Z
                    output.positionCS.z=0;
                #else
                    output.positionCS.z=output.positionCS.w;
                #endif
                output.uv=GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float screenAspect=_ScaledScreenParams.x/_ScaledScreenParams.y;
                float imageAspect=_MainTex_TexelSize.z/_MainTex_TexelSize.w;
                // Aspect-fill: crop rather than stretch or expose borders, at every zoom level.
                float2 span=float2(min(1,screenAspect/imageAspect),min(1,imageAspect/screenAspect));
                float2 uv=input.uv*span+(1-span)*saturate(_Focus.xy);
                half3 colour=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                half luminance=dot(colour,half3(.2126,.7152,.0722));
                colour=lerp(luminance.xxx,colour,_Saturation)*_Tint.rgb*_Brightness;
                return half4(colour,1);
            }
            ENDHLSL
        }
    }
}
