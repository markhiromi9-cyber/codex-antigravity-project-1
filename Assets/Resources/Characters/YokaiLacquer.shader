Shader "CrimsonKagura/YokaiLacquer"
{
    Properties
    {
        [NoScaleOffset] _Ink ("Mask paintings and lacquerwork",2D)="white" {}
        [NoScaleOffset] _NormalMap ("Lacing, engraving and hammered metal",2D)="bump" {}
        [NoScaleOffset] _Finish ("Metal, gloss, crease visibility, material ID",2D)="white" {}
        _Kind ("Spirit, soldier, ronin, avatar",Float)=0
        _Part ("Body, robe, greaves, sword, charms",Float)=0
        _Dissolve ("Purification",Range(0,1))=0
        _OutlineWidth ("Ink width in pixels at 1080p",Range(0,4))=1.18
        [HDR] _BurnColor ("Purification flame",Color)=(1.8,.59,.11,1)
        [HDR] _EmissionColor ("Impact flash",Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "FestivalSurface.hlsl"
        TEXTURE2D(_Ink); SAMPLER(sampler_Ink);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        TEXTURE2D(_Finish); SAMPLER(sampler_Finish);
        CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor, _BurnColor;
            float _Kind, _Part, _Dissolve, _OutlineWidth;
        CBUFFER_END

        float SpiritHash(float3 p)
        {
            p=frac(p*.1031);
            p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        float SpiritNoise(float3 p)
        {
            float3 cell=floor(p), w=frac(p); w=w*w*(3-2*w);
            return lerp(lerp(lerp(SpiritHash(cell),SpiritHash(cell+float3(1,0,0)),w.x),
                             lerp(SpiritHash(cell+float3(0,1,0)),SpiritHash(cell+float3(1,1,0)),w.x),w.y),
                        lerp(lerp(SpiritHash(cell+float3(0,0,1)),SpiritHash(cell+float3(1,0,1)),w.x),
                             lerp(SpiritHash(cell+float3(0,1,1)),SpiritHash(cell+1),w.x),w.y),w.z);
        }
        half Purification(float3 world)
        {
            if(_Dissolve<=0) return 0;
            float noise=.65*SpiritNoise(world*4.3)+.35*SpiritNoise(world*11.7+15.6);
            float field=.7*noise+.3*saturate(world.y/3.8);
            float remaining=field-lerp(-.082,1.04,_Dissolve);
            clip(remaining);
            return 1-smoothstep(.003,.082,remaining);
        }

        // Stable object-space charts keep each mask and plate attached to its joint as it swings.
        void LacquerChart(float3 p,out float2 tex,out float2 gradUV,out half coverage,out half mask)
        {
            float azimuth=atan2(p.x,p.z+.00001)*.159155+.5;
            float2 uv=float2(azimuth,p.y*1.8),cell=float2(0,0);
            coverage=0; mask=0;
            if(_Part<.5)
            {
                if(_Kind<.5){cell=float2(3,0); uv=float2(azimuth*1.5,(p.y-.42)*1.85); coverage=.50;}
                else if(p.y>.45 && p.y<1.44)
                {
                    float pitch=abs(p.x)>.32?.09:.123;
                    uv=float2(azimuth*1.4,(p.y-.54)/(4*pitch)); coverage=.91;
                }
                float faceCenter=_Kind<.5?1.04:1.60;
                float2 face=float2(.5-p.x/.545,(p.y-faceCenter+.202)/.425);
                if(p.z>.108 && all(face>.005) && all(face<.995))
                {
                    uv=face; cell=float2(_Kind,1);
                    coverage=smoothstep(.108,.158,p.z); mask=coverage;
                }
            }
            else if(_Part<1.5){uv=float2(p.x*2.3,p.y*2.1);cell=float2(1,0);coverage=.86;}
            else if(_Part<2.5){uv=float2(azimuth*.85,p.y*2.8);coverage=.72;}
            else if(_Part<3.5){uv=float2(p.z*1.32,p.x*1.12+.5);cell=float2(2,0);coverage=.85*smoothstep(.17,.21,p.z);}
            gradUV=uv*float2(.25,.5);
            tex=(cell+clamp(frac(uv),.006,.994))*float2(.25,.5);
        }
        half3 LacquerNormal(half3 n,float3 world,float2 tex,float2 gradUV)
        {
            half4 packed=SAMPLE_TEXTURE2D_GRAD(_NormalMap,sampler_NormalMap,tex,ddx(gradUV),ddy(gradUV));
            return PigmentNormal(normalize(n),world,gradUV,UnpackNormalScale(packed,.59));
        }
        ENDHLSL

        Pass
        {
            Name "PaintedLacquer"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex YokaiVertex
            #pragma fragment YokaiFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            struct LacquerSurface
            {
                float4 clip:SV_POSITION;
                float3 local:TEXCOORD0;
                float3 world:TEXCOORD1;
                half3 normal:TEXCOORD2;
                half3 dye:COLOR;
                half fog:TEXCOORD3;
                half3 lamps:TEXCOORD4;
            };
            LacquerSurface YokaiVertex(FestivalVertex v)
            {
                LacquerSurface o;
                o.local=v.pos; o.world=TransformObjectToWorld(v.pos); o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal); o.dye=v.dye.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.dye=SRGBToLinear(o.dye);
                #endif
                o.fog=ComputeFogFactor(o.clip.z);o.lamps=VertexLighting(o.world,o.normal);
                return o;
            }
            half4 YokaiFragment(LacquerSurface i):SV_Target
            {
                half edge=Purification(i.world);
                float2 tex,gradUV; half coverage,mask;
                LacquerChart(i.local,tex,gradUV,coverage,mask);
                half4 ink=SAMPLE_TEXTURE2D_GRAD(_Ink,sampler_Ink,tex,ddx(gradUV),ddy(gradUV));
                half4 finish=SAMPLE_TEXTURE2D_GRAD(_Finish,sampler_Finish,tex,ddx(gradUV),ddy(gradUV));
                float3 n=LacquerNormal(i.normal,i.world,tex,gradUV);
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half3 base=lerp(i.dye,ink.rgb,ink.a*coverage);
                half cloth=_Part==1?1:0;
                half flame=_Kind<.5 && _Part<.5 ? 1:0;
                half metal=finish.r*(1-cloth*.76)*(1-flame*.95);
                half rough=lerp(.71,.17,finish.g);
                Light sun=GetMainLight(FestivalShadowCoord(i.world));
                half key=smoothstep(-.11,.13,dot(n,sun.direction))*sun.shadowAttenuation;
                AmbientOcclusionFactor ao=CreateAmbientOcclusionFactor(GetNormalizedScreenSpaceUV(i.clip),finish.b);
                half3 shadow=lerp(half3(.24,.22,.36),half3(.48,.50,.64),n.y*.5+.5);
                half3 color=base*lerp(shadow*lerp(.35,1,ao.indirectAmbientOcclusion),
                    (half3(1,.93,.98)+sun.color*.13)*ao.directAmbientOcclusion,key);
                half3 f0=lerp(half3(.045,.049,.071),base+.11,metal);
                half coat=(1-cloth)*(1-flame);
                color+=sun.color*sun.shadowAttenuation*(LacquerSpecular(n,view,sun.direction,rough,f0)+
                    LacquerSpecular(n,view,sun.direction,.19,half3(.054,.060,.084))*coat);
                half rim=pow(1-saturate(dot(n,view)),3.1);
                color+=rim*(base*.22+half3(.06,.085,.145))*(.46+.54*key);
                half curse=smoothstep(.045,.28,ink.r-max(ink.g,ink.b))*ink.a*coverage;
                color+=curse*lerp(half3(.55,.022,.025),half3(.98,.068,.026),mask);
                color+=flame*(base*.45+rim*half3(.14,.32,.53))+base*i.lamps*.62;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                    uint lights=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lights)
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        color+=lamp.color*lamp.distanceAttenuation*(base*saturate(dot(n,lamp.direction))*.66+
                            LacquerSpecular(n,view,lamp.direction,rough,f0));
                    LIGHT_LOOP_END
                #endif
                color=lerp(color,_BurnColor.rgb*1.8+half3(1,.65,.25)*pow(edge,4),edge);
                return half4(MixFog(color+_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FestivalDepthVertex
            #pragma fragment YokaiNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            void YokaiNormals(FestivalDepth i, out half4 normal:SV_Target0
                #if defined(_WRITE_RENDERING_LAYERS)
                ,out uint layers:SV_Target1
                #endif
                )
            {
                Purification(i.world);
                float2 tex,gradUV; half coverage,mask;
                LacquerChart(i.local,tex,gradUV,coverage,mask);
                normal=FestivalEncodedNormal(LacquerNormal(i.normal,i.world,tex,gradUV));
                #if defined(_WRITE_RENDERING_LAYERS)
                    layers=EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FestivalDepthVertex
            #pragma fragment DepthCut
            half4 DepthCut(FestivalDepth i):SV_Target { Purification(i.world); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FestivalCasterVertex
            #pragma fragment CasterCut
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 CasterCut(FestivalDepth i):SV_Target { Purification(i.world); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "InkOutline"
            Tags { "LightMode"="KaguraOutline" }
            Cull Front ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex YokaiEdge
            #pragma fragment YokaiInk
            #pragma multi_compile_fog
            FestivalOutline YokaiEdge(FestivalVertex v)
            {
                return ExpandPigmentEdge(v,_OutlineWidth,lerp(half3(.029,.017,.05),half3(.12,.037,.04),saturate(v.dye.r-v.dye.b)));
            }
            half4 YokaiInk(FestivalOutline i):SV_Target
            {
                clip(i.coverage-.5);
                half edge=Purification(TransformObjectToWorld(i.local));
                return half4(MixFog(lerp(i.ink,_BurnColor.rgb,edge),i.fog),1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}