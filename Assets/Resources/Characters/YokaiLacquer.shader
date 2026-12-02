Shader "CrimsonKagura/YokaiLacquer"
{
    Properties
    {
        [NoScaleOffset] _Ink ("Mask paintings and lacquerwork", 2D) = "white" {}
        _Kind ("Spirit, soldier, ronin, avatar", Float) = 0
        _Part ("Torso, robe, greaves, sword, charms", Float) = 0
        [HDR] _EmissionColor ("Impact flash", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "PaintedLacquer"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Ink);
            SAMPLER(sampler_Ink);
            CBUFFER_START(UnityPerMaterial)
                float _Kind, _Part;
                half4 _EmissionColor;
            CBUFFER_END
            struct Vertex { float3 pos:POSITION; half3 normal:NORMAL; half4 dye:COLOR; };
            struct Surface
            {
                float4 pos:SV_POSITION;
                float3 local:TEXCOORD0;
                float3 world:TEXCOORD1;
                half3 normal:TEXCOORD2;
                half3 dye:COLOR;
                half fog:TEXCOORD3;
                half3 lamps:TEXCOORD4;
            };
            Surface vert(Vertex v)
            {
                Surface o;
                o.local=v.pos;
                o.world=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.dye=v.dye.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.dye=SRGBToLinear(o.dye);
                #endif
                o.fog=ComputeFogFactor(o.pos.z);
                o.lamps=VertexLighting(o.world,o.normal);
                return o;
            }
            // The imported pieces have stable local positions. The robe, plates and masks
            // therefore keep their painted strokes attached throughout each joint's swing.
            half4 tile(float2 uv,float2 cell)
            {
                float2 scale=float2(.25,.5);
                float2 safe=clamp(frac(uv),.006,.994);
                return SAMPLE_TEXTURE2D_GRAD(_Ink,sampler_Ink,(cell+safe)*scale,ddx(uv)*scale,ddy(uv)*scale);
            }
            half4 frag(Surface i):SV_Target
            {
                float3 p=i.local;
                half3 n=normalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float headY=_Kind<.5?1.04:1.60;
                float azimuth=atan2(p.x,p.z+.00001)*.159155+.5;
                half3 dye=i.dye;
                half gloss=.20;
                if(_Part<.5)
                {
                    if(_Kind<.5)
                    {
                        half4 flame=tile(float2(azimuth*1.5,(p.y-.42)*1.85),float2(3,0));
                        dye=lerp(dye,flame.rgb,flame.a*.47);
                    }
                    else if(p.y>.45 && p.y<1.44)
                    {
                        float pitch=abs(p.x)>.32?.09:.123;
                        half4 rows=tile(float2(azimuth*1.4,(p.y-.54)/(4*pitch)),float2(0,0));
                        dye=lerp(dye,rows.rgb,rows.a*.90);
                        gloss=.53;
                    }
                    float2 face=float2(.5-p.x/.545,(p.y-headY+.202)/.425);
                    if(p.z>.108 && all(face>.005) && all(face<.995))
                    {
                        half4 motifs=tile(face,float2(_Kind,1));
                        dye=lerp(dye,motifs.rgb,motifs.a*smoothstep(.108,.158,p.z));
                        gloss=.34;
                    }
                }
                else if(_Part<1.5)
                {
                    half4 brocade=tile(float2(p.x*2.3,p.y*2.1),float2(1,0));
                    dye=lerp(dye,brocade.rgb,brocade.a*.79);
                    gloss=.10;
                }
                else if(_Part<2.5)
                {
                    half4 greave=tile(float2(azimuth*.85,p.y*2.8),float2(0,0));
                    dye=lerp(dye,greave.rgb,greave.a*.67);
                    gloss=.46;
                }
                else if(_Part<3.5)
                {
                    half4 hamon=tile(float2(p.z*1.32,p.x*1.12+.5),float2(2,0));
                    dye=lerp(dye,hamon.rgb,hamon.a*.82*smoothstep(.17,.21,p.z));
                    gloss=.88;
                }
                else gloss=.65;
                float4 shadow=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadow=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light sun=GetMainLight(shadow);
                half key=dot(sun.direction,n)*.5+.5;
                half band=smoothstep(.38,.47,key)*sun.shadowAttenuation;
                half fill=saturate(dot(n,normalize(half3(-.43,.62,.58)))*.5+.5);
                half facing=saturate(abs(dot(view,n)));
                half3 violetShade=half3(.48,.49,.69)+fill*half3(.23,.22,.18);
                half3 color=dye*lerp(violetShade,half3(.98,.96,1.03)+.13*sun.color,band);
                half rim=pow(1-facing,3.4)*smoothstep(-.45,.77,n.y);
                half glint=smoothstep(.87,.94,dot(n,normalize(view+normalize(half3(-.50,.72,.48)))));
                color*=lerp(half3(.52,.45,.64),half3(1,1,1),smoothstep(.018,.16,facing));
                color+=(dye*.16+half3(.027,.024,.043))*(rim*.65+glint*gloss);
                color+=dye*i.lamps*.52;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lantern=GetAdditionalLight(lightIndex,i.world);
                        color+=dye*lantern.color*lantern.distanceAttenuation*saturate(dot(n,lantern.direction))*.58;
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(color+_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
