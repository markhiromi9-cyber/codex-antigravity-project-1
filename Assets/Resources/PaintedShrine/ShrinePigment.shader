Shader "CrimsonKagura/Painted shrine"
{
    Properties
    {
        _Surface("Brushwork", 2D) = "white" {}
        _VertexPaint("Authored vertex paint", Float) = 1
        _BaseColor("Pigment", Color) = (1,1,1,1)
        _MapScale("Repeats per metre", Float) = .28
        _MapStrength("Paint coverage", Range(0,1)) = 0
        _Saturation("Texture colour", Range(0,1)) = 1
        _LaidStone("Irregular flagstone courses", Float) = 0
        [HDR] _EmissionColor("Light through paper", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Surface);
            SAMPLER(sampler_Surface);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _EmissionColor;
            float _MapScale, _MapStrength, _Saturation, _VertexPaint, _LaidStone;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normalWS:TEXCOORD1;
                half4 pigmentAndFog:TEXCOORD2;
                half3 vertexLights:TEXCOORD3;
            };
            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                half3 pigment=lerp(half3(1,1,1),v.color.rgb,_VertexPaint);
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment=SRGBToLinear(pigment);
                #endif
                o.pigmentAndFog=half4(pigment,ComputeFogFactor(o.positionCS.z));
                o.vertexLights=VertexLighting(o.world,o.normalWS);
                return o;
            }
            float2 quarryOffset(float2 cellId)
            {
                float3 h=frac(cellId.xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.xx+h.yz)*h.zy);
            }
            half3 stonePatch(float2 uv, float2 cellId, float2 dx, float2 dy)
            {
                float2 offset=quarryOffset(cellId);
                float2 flip=step(.5,offset)*2-1;
                half3 pigment=SAMPLE_TEXTURE2D_GRAD(_Surface,sampler_Surface,uv*flip+offset,dx*flip,dy*flip).rgb;
                return pigment*lerp(.89,1.09,offset.y);
            }
            half3 flagstone(float2 uv)
            {
                // Three staggered samples keep the painted mortar and gold cracks from repeating in rows.
                float2 patchSpace=float2(uv.x*.48+uv.y*.23,uv.y*.43-uv.x*.17);
                float2 cell=floor(patchSpace), f=frac(patchSpace);
                float2 corner=f.x+f.y>1 ? float2(1,1) : float2(0,0);
                float2 sides=corner.x>.5 ? 1-f.yx : f;
                float3 weights=pow(float3(abs(1-f.x-f.y),sides),6);
                weights/=max(dot(weights,float3(1,1,1)),.00001);
                float2 dx=ddx(uv),dy=ddy(uv);
                return weights.x*stonePatch(uv,cell+corner,dx,dy)
                     + weights.y*stonePatch(uv,cell+float2(1,0),dx,dy)
                     + weights.z*stonePatch(uv,cell+float2(0,1),dx,dy);
            }
            half4 frag(Varyings i):SV_Target
            {
                half3 n=normalize(i.normalWS);
                half3 base=i.pigmentAndFog.rgb*_BaseColor.rgb;
                if (_MapStrength > 0)
                {
                    float3 pos=i.world*_MapScale;
                    half3 blend=pow(abs(n),4);
                    blend/=max(dot(blend,half3(1,1,1)),.0001);
                    half3 paint;
                    if (_LaidStone>.5 && abs(n.y)>.8)
                        paint=flagstone(pos.xz);
                    else
                        paint=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,pos.zy).rgb*blend.x
                               +SAMPLE_TEXTURE2D(_Surface,sampler_Surface,pos.xz).rgb*blend.y
                               +SAMPLE_TEXTURE2D(_Surface,sampler_Surface,pos.xy).rgb*blend.z;
                    half lum=dot(paint,half3(.24,.61,.15));
                    half3 dyed=lerp(base*(.57+lum*1.75),paint*(.76+.24*sqrt(saturate(base))),_Saturation);
                    base=lerp(base,dyed,_MapStrength);
                }
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light moon=GetMainLight(shadowCoord);
                half lit=saturate(dot(n,moon.direction)) * moon.shadowAttenuation;
                half soft=max(.032,fwidth(lit));
                half cel=.48*smoothstep(.18-soft,.18+soft,lit)+.52*smoothstep(.66-soft,.66+soft,lit);
                half3 shaded=base*(half3(.64,.65,.85)+cel*half3(.41,.36,.24)) + base*i.vertexLights;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lantern=GetAdditionalLight(lightIndex,i.world);
                        shaded+=base*lantern.color*lantern.distanceAttenuation*saturate(dot(n,lantern.direction));
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(shaded+_EmissionColor.rgb,i.pigmentAndFog.a),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
