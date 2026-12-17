Shader "ValleyTD/Calm Diorama Terrain"
{
    Properties
    {
        [Toggle] _IslandDisabled ("Disabled island", Float) = 0
        _BaseColor ("Base colour", Color) = (.518,.596,.31,1)
        _LightColor ("Light patch colour", Color) = (.588,.659,.357,1)
        [Toggle] _UsePalette ("Use five patch colours", Float) = 0
        _PatchColor3 ("Patch colour 3", Color) = (.557,.588,.208,1)
        _PatchColor4 ("Patch colour 4", Color) = (.459,.494,.169,1)
        _PatchColor5 ("Patch colour 5", Color) = (.624,.635,.18,1)
        _PatternScale ("Patch density (smaller = larger patches)", Range(.08,2)) = .3
        _Variation ("Patch variation", Range(0,1)) = .55
        _SoftGrass ("Soft grass mottling", Range(0,1)) = 0
        _GrassMottleScale ("Grass mottle density", Range(.2,8)) = 1.8
        _GrassPatchSoftness ("Grass patch edge softness", Range(.02,.8)) = .16
        _GrassSurfaceDetail ("Grass surface texture", Range(0,1)) = 0
        _RaisedLightness ("Raised grass lightness", Range(0,.2)) = .055
        _CliffDepthShade ("Cliff depth shading", Range(0,.4)) = 0
        _CliffSurfaceDetail ("Stone surface texture", Range(0,1)) = 0
        _CliffShadeFloor ("Minimum cliff shade", Range(0,.4)) = 0
        [Enum(Grass,0,Cliff,1)] _TerrainType ("Surface", Float) = 0
        [HideInInspector] _TerrainHeight ("Hex height", Float) = 1
        [HideInInspector] _BaseMap ("Legacy texture", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Alpha cutoff", Float) = .5
        [HideInInspector] _BoardFade ("Board opacity", Float) = 1
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _IslandDisabled;
            half4 _BaseColor, _LightColor, _PatchColor3, _PatchColor4, _PatchColor5;
            float4 _BaseMap_ST;
            float _UsePalette, _PatternScale, _Variation, _RaisedLightness, _TerrainType, _TerrainHeight, _Cutoff;
            float _BoardFade, _SoftGrass, _GrassMottleScale, _CliffDepthShade, _GrassPatchSoftness, _GrassSurfaceDetail, _CliffShadeFloor, _CliffSurfaceDetail;
        CBUFFER_END
            half4 IslandDisabledColour(half4 colour)
            {
                half grey=dot(colour.rgb,half3(.2126,.7152,.0722));
                colour.rgb=lerp(colour.rgb,grey.xxx*.75h,saturate(_IslandDisabled));
                return colour;
            }
        // Editor diagnostic globals; zero leaves production rendering unchanged.
        float _GrassDiagnosticUnlit, _GrassDiagnosticNoRaisedLightness;
        float2 PatchHash(float2 p)
        {
            return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3))))*43758.5453);
        }
        float PatchCross(float2 a, float2 b) { return a.x*b.y-a.y*b.x; }
        float2 PatchVertex(float2 cell)
        {
            float2 patchPosition=cell+(PatchHash(cell)-.5)*.35;
            return float2(patchPosition.x+patchPosition.y*.35,patchPosition.y);
        }
        bool InsidePatch(float2 p,float2 a,float2 b,float2 c)
        {
            return PatchCross(b-a,p-a)>=0 && PatchCross(c-b,p-b)>=0 && PatchCross(a-c,p-c)>=0;
        }
        half PatchShade(float2 position)
        {
            // Jittered, shared vertices give broad straight-edged triangles in world space.
            float2 grid=floor(float2(position.x-position.y*.35,position.y));
            [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
            {
                float2 cell=grid+float2(x,y);
                float2 a=PatchVertex(cell),b=PatchVertex(cell+float2(1,0));
                float2 c=PatchVertex(cell+float2(0,1)),d=PatchVertex(cell+1);
                if(InsidePatch(position,a,b,c))return PatchHash(cell+73).x;
                if(InsidePatch(position,b,d,c))return PatchHash(cell+137).x;
            }
            return .5;
        }
        // Smooth world-space variation stays continuous across adjoining hexes.
        float GrassNoise(float2 p)
        {
            float2 cell=floor(p), t=frac(p);
            t=t*t*(3-2*t);
            return lerp(lerp(PatchHash(cell).x,PatchHash(cell+float2(1,0)).x,t.x),
                        lerp(PatchHash(cell+float2(0,1)).x,PatchHash(cell+1).x,t.x),t.y);
        }
        half GrassMottle(float2 p)
        {
            p*=_GrassMottleScale;
            // Break up straight patch boundaries without blurring the whole surface.
            if(_GrassSurfaceDetail>0)
                p+=(float2(GrassNoise(p*3.4+13),GrassNoise(p*3.4+57))-.5)*(.22*_GrassSurfaceDetail);
            // Irregular colour patches with quiet interiors and softly joined edges.
            float2 cell=floor(p);
            float nearest=100,second=100,shade=.5,secondShade=.5;
            [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
            {
                float2 key=cell+float2(x,y);
                float2 centre=key+.5+(PatchHash(key)-.5)*.8;
                float distance=dot(p-centre,p-centre);
                float value=PatchHash(key+73).x;
                if(distance<nearest)
                {
                    second=nearest;secondShade=shade;
                    nearest=distance;shade=value;
                }
                else if(distance<second){second=distance;secondShade=value;}
            }
            float edgeBlend=.5*(1-smoothstep(0,max(_GrassPatchSoftness,.001),second-nearest));
            float patches=lerp(shade,secondShade,edgeBlend);
            // Fine, low-contrast variation breaks up the flat fill without stippled noise.
            float2 detail=p*9;
            float footprint=max(length(ddx(detail)),length(ddy(detail)));
            float detailFade=1-smoothstep(.4,1,footprint);
            float grain=GrassNoise(detail+41)-.5;
            float original=patches+grain*.12*detailFade;
            // Medium-scale mottling and faint short fibres read as grass within each patch.
            float mottle=GrassNoise(p*3.1+23)-.5;
            float2 fibreUV=p*7;
            float2 fibreCell=floor(fibreUV),fibreLocal=frac(fibreUV)-.5;
            float2 random=PatchHash(fibreCell+137);
            float slant=(random.x-.5)*.8;
            float strokeDistance=abs(fibreLocal.x+fibreLocal.y*slant);
            float aa=max(fwidth(strokeDistance),.015);
            float fibre=(1-smoothstep(.025,.025+aa,strokeDistance))*(1-smoothstep(.12,.38,abs(fibreLocal.y)));
            float textured=.5+(patches-.5)*.8+mottle*.28+grain*.18*detailFade+(fibre-.06)*.10*detailFade;
            return saturate(lerp(original,textured,_GrassSurfaceDetail));
        }
        half CliffMottle(float2 p)
        {
            p*=float2(2.2,1.4);
            float2 cell=floor(p);
            float nearest=100,second=100,shade=.5;
            [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
            {
                float2 key=cell+float2(x,y);
                float2 delta=p-key-.5-(PatchHash(key)-.5)*.65;
                float distance=dot(delta,delta);
                if(distance<nearest){second=nearest;nearest=distance;shade=PatchHash(key+29).x;}
                else second=min(second,distance);
            }
            float fine=GrassNoise(p*6+43)-.5;
            float joint=1-smoothstep(.01,.065,second-nearest);
            return saturate(.18+shade*.64+fine*.12-joint*.08);
        }
        ENDHLSL
        Pass
        {
            Name "TerrainLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite] Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TerrainVertex
            #pragma fragment TerrainFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct TerrainAttributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct TerrainVaryings { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half fog:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            TerrainVaryings TerrainVertex(TerrainAttributes input)
            {
                TerrainVaryings output=(TerrainVaryings)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position=GetVertexPositionInputs(input.positionOS.xyz);output.positionCS=position.positionCS;output.positionWS=position.positionWS;
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);output.fog=ComputeFogFactor(position.positionCS.z);return output;
            }
            half4 TerrainFragment(TerrainVaryings input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 projection=_TerrainType>.5?float2(dot(input.positionWS,float3(.78,.22,.63)),dot(input.positionWS,float3(.1,1,.33))):input.positionWS.xz;
                half shade=PatchShade(projection*_PatternScale);
                if(_TerrainType<.5 && _SoftGrass>0)
                    shade=lerp(shade,GrassMottle(projection),_SoftGrass);
                if(_TerrainType>.5 && _CliffSurfaceDetail>0)
                    shade=lerp(shade,CliffMottle(projection),_CliffSurfaceDetail);
                half3 colour=lerp(_BaseColor.rgb,_LightColor.rgb,shade*_Variation);
                if(_UsePalette>.5)
                {
                    half3 patchColour=shade<.2?_BaseColor.rgb:shade<.4?_LightColor.rgb:shade<.6?_PatchColor3.rgb:shade<.8?_PatchColor4.rgb:_PatchColor5.rgb;
                    colour=lerp(_BaseColor.rgb,patchColour,_Variation);
                }
                if(_TerrainType>.5 && _CliffDepthShade>0)
                {
                    float localHeight=TransformWorldToObject(input.positionWS).y/max(_TerrainHeight,.01);
                    colour*=lerp(1-_CliffDepthShade,1,smoothstep(0,1,localHeight));
                }
                if(_TerrainType<.5)colour+=_RaisedLightness*step(1.5,_TerrainHeight)*(1-saturate(_GrassDiagnosticNoRaisedLightness));
                if(_TerrainType<.5 && _GrassDiagnosticUnlit>.5)return IslandDisabledColour(half4(colour,_BoardFade));
                InputData lighting=(InputData)0;lighting.positionWS=input.positionWS;lighting.positionCS=input.positionCS;
                lighting.normalWS=NormalizeNormalPerPixel(input.normalWS);
                if(_TerrainType>.5 && _CliffSurfaceDetail>0)
                {
                    float3 local=TransformWorldToObject(input.positionWS);
                    float sideAngle=(floor(atan2(local.z,local.x)/1.04719755)+.5)*1.04719755;
                    half3 faceNormal=TransformObjectToWorldNormal(float3(cos(sideAngle),0,sin(sideAngle)));
                    lighting.normalWS=normalize(lerp(lighting.normalWS,faceNormal,_CliffSurfaceDetail*.45));
                }
                lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);lighting.fogCoord=input.fog;
                lighting.vertexLighting=VertexLighting(input.positionWS,lighting.normalWS);lighting.bakedGI=SampleSH(lighting.normalWS);
                lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);lighting.shadowMask=half4(1,1,1,1);
                SurfaceData surface=(SurfaceData)0;surface.albedo=colour;surface.alpha=1;surface.occlusion=1;surface.normalTS=half3(0,0,1);surface.metallic=0;surface.smoothness=0;
                half4 result=UniversalFragmentPBR(lighting,surface);
                if(_TerrainType>.5)result.rgb=max(result.rgb,colour*_CliffShadeFloor);
                result.rgb=MixFog(result.rgb,input.fog);result.a=_BoardFade;return IslandDisabledColour(result);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
