Shader "ValleyTD/Projectile Lab Transparent"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (1,1,1,1)
        _Lighting ("Faceted Lighting", Range(0,1)) = 0
        _SoftEdges ("Soft Ribbon Edges", Range(0,1)) = 0
        [HideInInspector] _TrailHotCore ("Trail Hot Core", Float) = 0
        [HideInInspector] _TrailVapor ("Trail Vapor", Float) = 0
        [HideInInspector] _WakeSpread ("Wake Spread", Vector) = (0,0,0,0)
        [HideInInspector] _ErosionAmount ("Erosion Amount", Range(0,1)) = 0
        [HideInInspector] _ErosionSpeed ("Erosion Speed", Float) = 1
        [HideInInspector] _NoiseScale ("Noise Scale", Float) = 3
        [HideInInspector] _ErosionOrigin ("Erosion Origin", Vector) = (0,0,0,0)
        [HideInInspector] [HDR] _CoreLightColor ("Core Light Color", Color) = (1,.5,.1,1)
        [HideInInspector] _CoreLightPosition ("Core Light Position and Inverse Radius", Vector) = (0,0,0,1)
        [HideInInspector] _CoreLightIntensity ("Core Light Intensity", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _SMOKE_EROSION
            #pragma multi_compile_local _ _SMOKE_CORE_LIGHT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Lighting;
                half _SoftEdges;
                half _TrailHotCore;
                half _TrailVapor;
                float4 _WakeSpread;
                half _ErosionAmount;
                float _ErosionSpeed;
                float _NoiseScale;
                float4 _ErosionOrigin;
                half4 _CoreLightColor;
                float4 _CoreLightPosition;
                half _CoreLightIntensity;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float3 uvAge : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                half4 color : COLOR;
                float2 uv : TEXCOORD1;
                #if defined(_SMOKE_EROSION) || defined(_SMOKE_CORE_LIGHT)
                float4 worldPositionAge : TEXCOORD2;
                #endif
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 worldPosition = TransformObjectToWorld(input.positionOS.xyz);
                // Older segments of each shoulder wake move farther out to the side.
                worldPosition += _WakeSpread.xyz * smoothstep(0.0, 1.0, input.uvAge.x);
                output.positionCS = TransformWorldToHClip(worldPosition);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = input.uvAge.xy;
                #if defined(_SMOKE_EROSION) || defined(_SMOKE_CORE_LIGHT)
                output.worldPositionAge = float4(TransformObjectToWorld(input.positionOS.xyz), input.uvAge.z);
                #endif
                return output;
            }
            #if defined(_SMOKE_EROSION)
            float HashCell(float3 cell)
            {
                cell = frac(cell * 0.1031);
                cell += dot(cell, cell.yzx + 33.33);
                return frac((cell.x + cell.y) * cell.z);
            }

            float ValueNoise(float3 p)
            {
                float3 cell = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float4 a = float4(HashCell(cell), HashCell(cell + float3(0,1,0)),
                    HashCell(cell + float3(0,0,1)), HashCell(cell + float3(0,1,1)));
                float4 b = float4(HashCell(cell + float3(1,0,0)), HashCell(cell + float3(1,1,0)),
                    HashCell(cell + float3(1,0,1)), HashCell(cell + 1.0));
                float4 x = lerp(a, b, f.x);
                return lerp(lerp(x.x, x.y, f.y), lerp(x.z, x.w, f.y), f.z);
            }
            #endif
            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = _BaseColor * input.color;
                Light light = GetMainLight();
                float3 normal = input.normalWS * rsqrt(max(dot(input.normalWS, input.normalWS), 0.000001));
                half shade = .4h + .6h * saturate(dot(normal, light.direction));
                color.rgb *= lerp(1.0h, shade, _Lighting);
                #if defined(_SMOKE_CORE_LIGHT)
                float3 toCore = _CoreLightPosition.xyz - input.worldPositionAge.xyz;
                float distanceSquared = dot(toCore, toCore);
                float facing = saturate(dot(normal, toCore * rsqrt(max(distanceSquared, .0001))));
                float distanceFromCore = sqrt(distanceSquared) * _CoreLightPosition.w;
                float falloff = 1.0 - smoothstep(.1, 1.1, distanceFromCore);
                color.rgb += _CoreLightColor.rgb * (_CoreLightIntensity * facing * falloff);
                #endif
                half edge = smoothstep(0.0h, .35h, min(input.uv.y, 1.0h - input.uv.y));
                color.a *= lerp(1.0h, edge, _SoftEdges);
                if (_TrailVapor > 0)
                {
                    half along = input.uv.x;
                    half across = input.uv.y * 2.0h - 1.0h;
                    half drift = sin(along * 17.0h) * .08h;
                    half wisp = saturate(1.0h - abs(across + drift) * 1.1h);
                    half bands = .72h + .28h * sin(along * 24.0h + across * 4.0h);
                    if (_TrailVapor > 1.5h)
                    {
                        half gap = lerp(.05h, .48h, smoothstep(0.0h, .55h, along));
                        half left = saturate(1.0h - abs(across + gap + drift) * 2.2h);
                        half right = saturate(1.0h - abs(across - gap + drift * .6h) * 2.2h);
                        wisp = saturate(max(left, right) + wisp * .22h);
                    }
                    color.a *= wisp * bands;
                }
                if (_TrailHotCore > 0)
                {
                    half crossSection = abs(input.uv.y * 2.0h - 1.0h);
                    half core = 1.0h - smoothstep(.10h, .46h, crossSection);
                    color.rgb += lerp(_BaseColor.rgb, half3(1, 1, 1), .65h) * (core * _TrailHotCore);
                }
                #if defined(_SMOKE_EROSION)
                float age = saturate(input.worldPositionAge.w);
                float progress = smoothstep(.28, .96, age * _ErosionSpeed);
                float3 noisePosition = (input.worldPositionAge.xyz - _ErosionOrigin.xyz) * _NoiseScale
                    - float3(.4, 1.6, .2) * age;
                float field = ValueNoise(noisePosition) - lerp(-.08, _ErosionAmount, progress);
                clip(field);
                color.a *= smoothstep(0.0, .055, field);
                #endif
                return color;
            }
            ENDHLSL
        }
    }
}
