Shader "ValleyTD/Projectile Orb Flare"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        _DepthOffset ("Depth Offset", Float) = 0
        _Star ("Star Flare", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5"
               "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _DepthOffset;
                half _Star;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 flareUV : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float diameter = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                centerVS.xy += input.positionOS.xy * diameter;
                // Place the flare at the near surface of its opaque orb.
                centerVS.z += _DepthOffset;
                output.positionCS = mul(UNITY_MATRIX_P, float4(centerVS, 1));
                output.flareUV = input.positionOS.xy * 2.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half distanceSquared = dot(input.flareUV, input.flareUV);
                half halo = saturate(1.0 - distanceSquared);
                half core = saturate(1.0 - distanceSquared * 6.5);
                half3 color = _Tint.rgb * (halo * halo * .45h)
                    + lerp(_Tint.rgb, half3(1, 1, 1), .7h) * (core * core);
                half2 uv = input.flareUV;
                half2 diagonal = abs(half2(uv.x + uv.y, uv.x - uv.y)) * .7071h;
                half2 rays = 1.0h - smoothstep(half2(.01h, .01h), half2(.09h, .07h), diagonal);
                half spokes = max(rays.x, rays.y * .72h) * halo * halo;
                color += lerp(_Tint.rgb, half3(1, 1, 1), .45h) * (spokes * _Star);
                return half4(color * _Tint.a, 0);
            }
            ENDHLSL
        }
    }
}
