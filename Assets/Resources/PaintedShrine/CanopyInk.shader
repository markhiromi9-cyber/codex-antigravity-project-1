Shader "CrimsonKagura/Painted foliage"
{
    Properties
    {
        _Surface("Botanical painting",2D)="white"{}
        _Crown("Canopy centre and translucency",Vector)=(0,3.9,0,.52)
        _EmissionColor("Lantern glow",Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
        CBUFFER_START(UnityPerMaterial)
        half4 _EmissionColor, _Crown;
        CBUFFER_END
        float3 _LightDirection;
        float3 _LightPosition;
        struct Branch
        {
            float3 position:POSITION; half3 normal:NORMAL; float2 uv:TEXCOORD0; half4 tint:COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Leaf
        {
            float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1;
            half4 inkAndFog:TEXCOORD2; half3 normal:TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Leaf vert(Branch v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Leaf o=(Leaf)0;
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.world=TransformObjectToWorld(v.position);
            float sway=sin(_Time.y*1.36+o.world.z*.73+o.world.y*.27)*.028;
            o.world.x+=sway*v.uv.y*v.uv.y;
            o.position=TransformWorldToHClip(o.world);
            // The radial crown carries illumination across intersecting sprays. A small local
            // curl keeps the individual leaves rounded within that shared light mass.
            half3 radial=SafeNormalize((v.position-_Crown.xyz)*float3(.80,.68,.80)+float3(0,1.05,0));
            half3 spray=v.normal;
            if(dot(spray,radial)<0) spray=-spray;
            half3 rounded=normalize(radial*.77+spray*.23+half3(0,(.5-abs(v.uv.x-.5))*.27,0));
            o.normal=TransformObjectToWorldNormal(rounded);
            o.uv=v.uv;
            o.inkAndFog=half4(v.tint.rgb,ComputeFogFactor(o.position.z));
            #ifndef UNITY_COLORSPACE_GAMMA
                o.inkAndFog.rgb=SRGBToLinear(o.inkAndFog.rgb);
            #endif
            return o;
        }
        half4 botanical(float2 uv)
        {
            half4 s=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,uv);
            clip(s.a-.44);
            return s;
        }
        ENDHLSL
        Pass
        {
            Name "CanopyForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            half4 frag(Leaf i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 s=botanical(i.uv);
                half3 n=normalize(i.normal), view=GetWorldSpaceNormalizeViewDir(i.world);
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light moon=GetMainLight(shadowCoord);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.position));
                half face=dot(n,moon.direction);
                half3 dye=s.rgb*lerp(i.inkAndFog.rgb,1,.29);
                half wrap=smoothstep(-.32,.77,face);
                half3 ambient=half3(.24,.29,.43)*ao.indirectAmbientOcclusion;
                half visibility=lerp(.22,1,moon.shadowAttenuation)*ao.directAmbientOcclusion;
                half3 color=dye*(ambient+moon.color*wrap*.87*visibility);
                half thin=saturate(.26+.44*(1-s.a)+.30*(1-dot(s.rgb,half3(.22,.66,.12))));
                half forwardScatter=pow(saturate(dot(view,-moon.direction)),3);
                half transmission=thin*(.35+.65*forwardScatter)*smoothstep(.10,.83,-face)*_Crown.w;
                color+=sqrt(dye)*moon.color*transmission*lerp(.38,1,moon.shadowAttenuation);
                return half4(MixFog(color+_EmissionColor.rgb,i.inkAndFog.a),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma vertex vert
            #pragma fragment depthNormals
            half4 depthNormals(Leaf i):SV_Target
            {
                botanical(i.uv);
                half3 n=normalize(i.normal);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma vertex shadowVert
            #pragma fragment shadow
            Leaf shadowVert(Branch v)
            {
                Leaf o=vert(v);
                float3 lightDir=_LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    lightDir=normalize(_LightPosition-o.world);
                #endif
                o.position=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,lightDir)));
                return o;
            }
            half4 shadow(Leaf i):SV_Target { botanical(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment depth
            half4 depth(Leaf i):SV_Target { botanical(i.uv); return 0; }
            ENDHLSL
        }
    }
}
