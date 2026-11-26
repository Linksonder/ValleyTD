Shader "ValleyTD/Sunspire Sparkle"
{
    Properties { [HDR] _Tint ("Sunlight", Color) = (2.3,1.65,0.65,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;output.color=input.color;return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p=(input.uv-.5)*2;
                float diamond=saturate(1-abs(p.x)-abs(p.y)*.6);
                float soft=pow(saturate(1-dot(p,p)),3)*.22;
                half3 tint=lerp(_Tint.rgb,half3(3,2.7,1.8),pow(diamond,5));
                return half4(tint*input.color.rgb,saturate(diamond*diamond+soft)*input.color.a*_Tint.a);
            }
            ENDHLSL
        }
    }
}
