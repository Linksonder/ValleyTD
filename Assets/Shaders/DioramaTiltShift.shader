Shader "Tower Defense/Diorama Tilt Shift"
{
    Properties
    {
        _Strength ("Strength", Range(0, 1)) = 1
        _FocusCenter ("Focus Centre (bottom to top)", Range(0, 1)) = 0.34
        _SharpBand ("Sharp Band Width", Range(0.05, 1)) = 0.34
        _Falloff ("Blur Transition", Range(0.01, 0.5)) = 0.26
        _BlurRadius ("Blur Radius at 1080p", Range(0, 20)) = 18
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Tilt Shift"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
                float _FocusCenter;
                float _SharpBand;
                float _Falloff;
                float _BlurRadius;
            CBUFFER_END

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float distanceFromBand = abs(uv.y - _FocusCenter) - _SharpBand * 0.5;
                float blur = smoothstep(0.0, max(_Falloff, 0.001), distanceFromBand) * _Strength;
                half4 centre = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (blur < 0.001 || _BlurRadius < 0.001)
                    return centre;

                // Match the apparent blur size across different game-view resolutions.
                float2 radius = _BlitTexture_TexelSize.xy * (_BlitTexture_TexelSize.w / 1080.0) * _BlurRadius * blur;
                half4 colour = centre;
                float totalWeight = 1.0;
                [unroll]
                for (int sampleIndex = 0; sampleIndex < 64; sampleIndex++)
                {
                    float sampleRadius = sqrt((sampleIndex + 0.5) / 64.0);
                    float angle = sampleIndex * 2.39996323;
                    float2 direction = float2(cos(angle), sin(angle));
                    float weight = exp(-2.0 * sampleRadius * sampleRadius);
                    colour += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv + direction * sampleRadius * radius)) * weight;
                    totalWeight += weight;
                }
                return colour / totalWeight;
            }
            ENDHLSL
        }
    }
}
