Shader "CrimsonKagura/Toon"
{
    Properties
    {
        [NoScaleOffset] _FaceMap("Face paint",2D)="white"{}
        _FacePaint("Enable face paint",Float)=0
        _Painted("Vertex paint",Range(0,1))=0
        _BaseColor("Pigment",Color)=(1,1,1,1)
        _ShadowTint("Moon shadow",Color)=(.086,.098,.169,1)
        _OutlineColor("Ink",Color)=(.06,.07,.12,1)
        _OutlineWidth("Ink pixels",Range(0,4))=1.6
        [HDR] _EmissionColor("Radiance",Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _ShadowTint, _OutlineColor, _EmissionColor;
        float _OutlineWidth, _Painted, _FacePaint;
        CBUFFER_END
        struct Vertex { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
        TEXTURE2D(_FaceMap); SAMPLER(sampler_FaceMap);
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Surface { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half fog:TEXCOORD2; half3 vertexLight:TEXCOORD3; half3 pigment:COLOR; float3 local:TEXCOORD4; };
            Surface vert(Vertex v)
            {
                Surface o;
                o.local=v.positionOS.xyz;
                o.pigment=v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.pigment=SRGBToLinear(o.pigment);
                #endif
                o.world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normalOS);
                o.fog=ComputeFogFactor(o.positionCS.z);
                o.vertexLight=VertexLighting(o.world,o.normal);
                return o;
            }
            half4 frag(Surface i):SV_Target
            {
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light key=GetMainLight(shadowCoord);
                half3 n=normalize(i.normal);
                half l=saturate(dot(n,key.direction))*key.shadowAttenuation;
                half w=max(.012,fwidth(l));
                half band=.42*smoothstep(.25-w,.25+w,l)+.58*smoothstep(.68-w,.68+w,l);
                half3 base=lerp(_BaseColor.rgb,i.pigment,_Painted);
                if (_FacePaint > .5 && i.local.z > .09)
                {
                    float2 uv=float2(.5-i.local.x/.78, (i.local.y-1.20)/.72);
                    half4 decal=SAMPLE_TEXTURE2D(_FaceMap,sampler_FaceMap,uv);
                    base=lerp(base,decal.rgb,decal.a);
                }
                half3 shade=_ShadowTint.rgb+base*lerp(.22,.76,_Painted);
                half3 color=lerp(shade,base*key.color,band);
                // A soft sky fill keeps painted eyes and the curvature of night-lit silk legible.
                half3 viewDir=GetWorldSpaceNormalizeViewDir(i.world);
                half keyFill=saturate(dot(n, normalize(half3(-.38,.67,.64)))*.5+.5);
                half rim=pow(1-saturate(dot(n,viewDir)),3);
                half3 painted=base*(.60+.44*keyFill+.22*band)+rim*(half3(.045,.032,.078)+base*.10);
                color=lerp(color,painted,_Painted);
                color+=base*i.vertexLight;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        color+=base*lamp.color*lamp.distanceAttenuation*saturate(dot(n,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(color+_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex outline
            #pragma fragment ink
            float4 outline(Vertex v):SV_POSITION
            {
                float4 clip=TransformObjectToHClip(v.positionOS.xyz);
                float3 viewNormal=TransformWorldToViewDir(TransformObjectToWorldNormal(v.normalOS));
                float2 axis=viewNormal.xy;
                clip.xy+=axis*rsqrt(max(dot(axis,axis),1e-5))*2*_OutlineWidth*clip.w/_ScaledScreenParams.xy;
                return clip;
            }
            half4 ink():SV_Target { return _OutlineColor; }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
