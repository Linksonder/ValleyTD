Shader "ValleyTD/Portal Energy"
{
    Properties
    {
        _BaseColor("Energy colour",Color)=(.1,.5,1,1)
        _Spark("Spark mode",Float)=0
        [HideInInspector] _PortalTime("Animation time",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 colour:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 colour:COLOR; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Spark;
                float _PortalTime;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;output.colour=input.colour;return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 p=input.uv*2-1;float r=length(p);
                if(_Spark>.5)return half4(_BaseColor.rgb*input.colour.rgb*1.5,saturate(1-r*r)*input.colour.a);
                float angle=atan2(p.y,p.x),time=_PortalTime;
                float rim=exp(-abs(r-.84)*35),halo=exp(-abs(r-.84)*10)*.25;
                float swirl=pow(saturate(sin(angle*3-r*13+time*2.5)),9)*(1-smoothstep(.35,.86,r));
                float core=(1-smoothstep(0,.8,r))*.12;
                float energy=rim+halo+swirl*.28+core;
                float mask=1-smoothstep(.9,1,r);
                return half4(_BaseColor.rgb*(1+rim),saturate(energy*mask)*_BaseColor.a);
            }
            ENDHLSL
        }
    }
}
