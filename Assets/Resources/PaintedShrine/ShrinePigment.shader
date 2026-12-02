Shader "CrimsonKagura/Painted shrine"
{
    Properties
    {
        _Surface("Brushwork", 2D) = "white" {}
        _SurfaceRelief("Slope XY, height and roughness", 2D) = "gray" {}
        _RainReflection("Captured shrine radiance", 2D) = "black" {}
        _ProbeCenter("Reflection centre", Vector) = (0,1,0,0)
        _ProbeExtent("Reflection box extents", Vector) = (10,6,12,0)
        _ProbeRepeat("Repeating gate interval", Float) = 0
        _VertexPaint("Authored vertex paint", Float) = 1
        _BaseColor("Pigment", Color) = (1,1,1,1)
        _MapScale("Repeats per metre", Float) = .28
        _MapStrength("Paint coverage", Range(0,1)) = 0
        _Saturation("Texture colour", Range(0,1)) = 1
        _LaidStone("Irregular flagstone courses", Float) = 0
        _Gloss("Finish reflectance", Range(0,1)) = .1
        [HDR] _EmissionColor("Light through paper", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
        TEXTURE2D(_SurfaceRelief); SAMPLER(sampler_SurfaceRelief);
        TEXTURE2D(_RainReflection); SAMPLER(sampler_RainReflection);
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _EmissionColor;
        float4 _ProbeCenter, _ProbeExtent;
        float _MapScale, _MapStrength, _Saturation, _LaidStone, _Gloss, _ProbeRepeat, _VertexPaint;
        CBUFFER_END
        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 pigmentAndFog : TEXCOORD2;
            half3 vertexLights : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings vert(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o = (Varyings)0;
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.world = TransformObjectToWorld(v.positionOS);
            o.positionCS = TransformWorldToHClip(o.world);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            half3 paint = lerp(1, v.color.rgb, _VertexPaint);
            #ifndef UNITY_COLORSPACE_GAMMA
                paint = SRGBToLinear(paint);
            #endif
            o.pigmentAndFog = half4(paint, ComputeFogFactor(o.positionCS.z));
            o.vertexLights = VertexLighting(o.world,o.normalWS);
            return o;
        }
        struct BrushSample { half3 color; half4 relief; };
        BrushSample readBrush(float2 uv, float2 dx, float2 dy)
        {
            BrushSample s;
            s.color = SAMPLE_TEXTURE2D_GRAD(_Surface,sampler_Surface,uv,dx,dy).rgb;
            s.relief = SAMPLE_TEXTURE2D_GRAD(_SurfaceRelief,sampler_SurfaceRelief,uv,dx,dy);
            s.relief.xy = s.relief.xy*2-1;
            return s;
        }
        float2 quarryOffset(float2 cell)
        {
            float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
            h+=dot(h,h.yzx+33.33);
            return frac((h.xx+h.yz)*h.zy);
        }
        BrushSample stonePatch(float2 uv, float2 cell, float2 dx, float2 dy)
        {
            float2 offset=quarryOffset(cell), flip=step(.5,offset)*2-1;
            BrushSample s=readBrush(uv*flip+offset,dx*flip,dy*flip);
            s.color*=lerp(.91,1.07,offset.y);
            s.relief.xy*=flip;
            return s;
        }
        BrushSample flagstones(float2 uv, float2 dx, float2 dy)
        {
            float2 grid=float2(uv.x*.48+uv.y*.23,uv.y*.43-uv.x*.17);
            float2 cell=floor(grid), f=frac(grid);
            float2 corner=f.x+f.y>1 ? float2(1,1) : float2(0,0);
            float2 sides=corner.x>.5 ? 1-f.yx : f;
            half3 w=pow(float3(abs(1-f.x-f.y),sides),6);
            w/=max(w.x+w.y+w.z,.0001);
            BrushSample a=stonePatch(uv,cell+corner,dx,dy);
            BrushSample b=stonePatch(uv,cell+float2(1,0),dx,dy);
            BrushSample c=stonePatch(uv,cell+float2(0,1),dx,dy);
            a.color=a.color*w.x+b.color*w.y+c.color*w.z;
            a.relief=a.relief*w.x+b.relief*w.y+c.relief*w.z;
            return a;
        }
        struct Surface { half3 base; half3 normal; half height, rough, wet; };
        Surface getSurface(Varyings i)
        {
            Surface s;
            half3 n=normalize(i.normalWS);
            s.base=i.pigmentAndFog.rgb*_BaseColor.rgb;
            s.normal=n; s.height=.5; s.rough=.58; s.wet=0;
            if(_MapStrength<=0) return s;
            float3 p=i.world*_MapScale, dx=ddx(p), dy=ddy(p);
            half3 w=pow(abs(n),5);
            w/=max(w.x+w.y+w.z,.0001);
            half3 pigment=0, grad=0;
            half2 finish=0;
            if(w.x>.003)
            {
                BrushSample a=readBrush(p.zy,dx.zy,dy.zy);
                pigment+=w.x*a.color; finish+=w.x*a.relief.zw;
                grad.zy+=w.x*a.relief.xy;
            }
            if(w.y>.003)
            {
                BrushSample b;
                if(_LaidStone>.5) b=flagstones(p.xz,dx.xz,dy.xz);
                else b=readBrush(p.xz,dx.xz,dy.xz);
                pigment+=w.y*b.color; finish+=w.y*b.relief.zw;
                grad.xz+=w.y*b.relief.xy;
            }
            if(w.z>.003)
            {
                BrushSample c=readBrush(p.xy,dx.xy,dy.xy);
                pigment+=w.z*c.color; finish+=w.z*c.relief.zw;
                grad.xy+=w.z*c.relief.xy;
            }
            half lum=dot(pigment,half3(.24,.61,.15));
            half3 dyed=lerp(s.base*(.54+lum*1.85),pigment*(.76+.24*sqrt(saturate(s.base))),_Saturation);
            s.base=lerp(s.base,dyed,_MapStrength);
            s.height=finish.x; s.rough=finish.y;
            if(_LaidStone>.5 && n.y>.82)
            {
                // Water collects in the shallow basins between joints, with dry islands above them.
                float pool=.5+.23*sin(i.world.x*.73+i.world.z*.37)+.16*cos(i.world.z*1.17-i.world.x*.46)+.11*sin(i.world.x*1.91+i.world.z*.67);
                s.wet=smoothstep(.34,.59,pool+.17-.30*s.height)*smoothstep(.22,.64,n.y);
                s.rough=lerp(s.rough,.125,s.wet);
                s.base*=lerp(1,.65,s.wet);
            }
            grad-=n*dot(n,grad);
            s.normal=normalize(n+grad*_MapStrength*lerp(.86,.28,s.wet));
            return s;
        }
        half3 reflectedShrine(float3 world, float3 ray, half roughness)
        {
            float3 p=world-_ProbeCenter.xyz;
            if(_ProbeRepeat>.01) p.z-=_ProbeRepeat*floor(.5+p.z/_ProbeRepeat);
            p=clamp(p,-_ProbeExtent.xyz*.97,_ProbeExtent.xyz*.97);
            float3 invDir=rcp(max(abs(ray),.0001));
            float3 travel=(_ProbeExtent.xyz-p*sign(ray))*invDir;
            ray=normalize(p+min(travel.x,min(travel.y,travel.z))*ray);
            float2 uv=float2(atan2(ray.x,ray.z)*(1.0/(2*PI))+.5,asin(clamp(ray.y,-1,1))/PI+.5);
            return SAMPLE_TEXTURE2D_LOD(_RainReflection,sampler_RainReflection,uv,roughness*5.5).rgb;
        }
        half highlight(half3 n, half3 h, half roughness)
        {
            return pow(saturate(dot(n,h)),exp2(lerp(9.4,2.0,roughness)));
        }
        ENDHLSL
        Pass
        {
            Name "ShrineForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Surface s=getSurface(i);
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light moon=GetMainLight(shadowCoord);
                float2 screenUV=GetNormalizedScreenSpaceUV(i.positionCS);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(screenUV);
                half3 n=s.normal, view=GetWorldSpaceNormalizeViewDir(i.world);
                half cosine=dot(n,moon.direction), aa=max(.035,fwidth(cosine));
                half bands=.48*smoothstep(.12-aa,.23+aa,cosine)+.52*smoothstep(.55-aa,.69+aa,cosine);
                half3 indirect=half3(.18,.22,.36)*lerp(.81,1.10,s.height)*ao.indirectAmbientOcclusion;
                half3 direct=moon.color*bands*moon.shadowAttenuation*ao.directAmbientOcclusion;
                half sheen=lerp(_Gloss,.84,s.wet);
                half3 lit=s.base*(indirect+.86*direct+i.vertexLights*.76);
                lit+=moon.color*highlight(n,SafeNormalize(view+moon.direction),s.rough)*sheen*moon.shadowAttenuation*ao.directAmbientOcclusion;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=screenUV;
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        half diffuse=saturate(dot(n,lamp.direction)*.85+.15);
                        half spec=highlight(n,SafeNormalize(view+lamp.direction),s.rough);
                        half3 warmth=lamp.color*lamp.distanceAttenuation*ao.directAmbientOcclusion;
                        lit+=warmth*(s.base*(diffuse+.055*ao.indirectAmbientOcclusion)+spec*sheen);
                    LIGHT_LOOP_END
                #endif
                if(s.wet>.001)
                {
                    half grazing=pow(1-saturate(dot(n,view)),3.5);
                    half3 env=reflectedShrine(i.world,reflect(-view,n),s.rough+.08);
                    half fresnel=(.105+.62*grazing)*s.wet*ao.indirectAmbientOcclusion;
                    lit=lerp(lit,env,fresnel);
                }
                return half4(MixFog(lit+_EmissionColor.rgb,i.pigmentAndFog.a),1);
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
            #pragma vertex depthNormalsVertex
            #pragma fragment depthNormals
            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            DepthVaryings depthNormalsVertex(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                DepthVaryings o=(DepthVaryings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(v.positionOS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 depthNormals(DepthVaryings i):SV_Target
            {
                // AO follows the carved silhouette. Fine brush relief is lit in the forward pass.
                half3 n=normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
