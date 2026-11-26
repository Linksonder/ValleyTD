Shader "ValleyTD/Sunspire Radiant Hex"
{
    Properties
    {
        [HDR] _Tint ("Sunlight", Color) = (1.8,1.05,0.2,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _Age ("Age", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Opacity, _Age;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p=(input.uv-.5)*2.12;
                float breath=sin(_Age*2.2);
                float borderRadius=.935+.008*breath;
                float2 q=abs(p);
                float hex=max(q.y/.8660254,q.x+q.y/1.7320508);
                clip(1.055-hex);
                float edge=abs(hex-borderRadius);
                float border=1-smoothstep(.005,.018,edge);
                float halo=exp(-edge*32)*.3;
                float fill=(1-smoothstep(.90,.96,hex))*.065;
                float radius=length(p)/(1+.045*breath);
                float angle=atan2(p.y,p.x)-_Age*.18;
                float spoke=pow(saturate(1-abs(frac(angle*1.27323954+.5)-.5)*3.6),1.5);
                float rayRadius=lerp(.265,.54,spoke);
                float rays=smoothstep(.25,.27,radius)*(1-smoothstep(rayRadius-.012,rayRadius,radius));
                float ring=1-smoothstep(.008,.018,abs(radius-.205));
                float disk=(1-smoothstep(.145,.16,radius))*.34;
                float corners=0;
                [unroll] for(int i=0;i<6;i++)
                {
                    float a=i*1.04719755;
                    float2 c=float2(cos(a),sin(a))*borderRadius;
                    float2 d=p-c;
                    corners+=1-smoothstep(.015,.075,abs(d.x)+abs(d.y)*1.4);
                }
                float pulse=.78+.22*breath;
                float symbol=(rays*.65+ring*.9+disk)*(.83+.17*sin(_Age*2.2+.6));
                half3 gold=_Tint.rgb*((fill+halo+border*.9+corners*.65)*pulse+symbol);
                gold+=half3(1,.85,.45)*(border*.24+corners*.5)*pulse;
                return half4(gold*_Opacity,0);
            }
            ENDHLSL
        }
    }
}
