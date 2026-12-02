Shader "CrimsonKagura/StarSilk"
{
    Properties
    {
        [NoScaleOffset] _Pattern ("Embroidery and hair ribbons", 2D) = "black" {}
        [NoScaleOffset] _FaceMap ("Face paint", 2D) = "black" {}
        _FacePaint ("Project face paint", Float) = 0
        [HDR] _EmissionColor ("Impact flash", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor;
            float _FacePaint;
        CBUFFER_END
        struct In
        {
            float3 positionOS : POSITION;
            half3 normalOS : NORMAL;
            half4 dye : COLOR;
            float2 uv : TEXCOORD0;
        };
        ENDHLSL
        Pass
        {
            Name "SilkForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Pattern);
            SAMPLER(sampler_Pattern);
            TEXTURE2D(_FaceMap);
            SAMPLER(sampler_FaceMap);
            struct Surface
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 dye : COLOR;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half3 vertexLight : TEXCOORD4;
                float3 local : TEXCOORD5;
            };
            Surface Vertex(In i)
            {
                Surface o;
                o.world=TransformObjectToWorld(i.positionOS);
                o.local=i.positionOS;
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normalOS);
                o.uv=i.uv; o.dye=i.dye.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.dye=SRGBToLinear(o.dye);
                #endif
                o.fog=ComputeFogFactor(o.clip.z);
                o.vertexLight=VertexLighting(o.world,o.normal);
                return o;
            }
            half4 Fragment(Surface i) : SV_Target
            {
                half4 pattern=SAMPLE_TEXTURE2D(_Pattern,sampler_Pattern,i.uv);
                // Strands borrow a fine sheen from the atlas and keep their blue-to-pink dyed roots and tips.
                bool hair=i.uv.x>=.25 && i.uv.x<.50 && i.uv.y>=.5;
                half weight=hair ? pattern.a*.40 : pattern.a;
                half3 base=lerp(i.dye,pattern.rgb,weight);
                if (_FacePaint>.5 && i.local.z>.09)
                {
                    float2 faceUV=float2(.5-i.local.x/.78,(i.local.y-1.20)/.72);
                    half4 paint=SAMPLE_TEXTURE2D(_FaceMap,sampler_FaceMap,faceUV);
                    base=lerp(base,paint.rgb,paint.a);
                }
                half3 n=normalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light sun=GetMainLight(shadowCoord);
                half key=dot(n,sun.direction)*.5+.5;
                half light=smoothstep(.41,.49,key)*sun.shadowAttenuation;
                half bounce=saturate(dot(n,normalize(half3(-.35,.66,.52)))*.5+.5);
                half3 shade=half3(.51,.50,.72)+bounce*half3(.26,.24,.19);
                half3 lit=lerp(shade,half3(1.01,.98,1.04)+.11*sun.color,light);
                half rim=pow(1-saturate(dot(n,view)),4)*smoothstep(-.3,.6,n.y);
                // A narrow pigment edge darkens the surface itself, including the front of two-sided
                // lace and lined bells. Extruding their back sides would paint over the embroidery.
                half edge=smoothstep(.025,.21,abs(dot(n,view)));
                half3 c=base*(lit+i.vertexLight*.50)*lerp(half3(.54,.49,.68),half3(1,1,1),edge)
                    +rim*(half3(.009,.008,.025)+base*.065);
                half form=smoothstep(-.52,.65,dot(n,normalize(half3(-.44,.71,.55))));
                c*=lerp(half3(.79,.74,.87),half3(1.10,1.05,1.02),form);
                if (hair)
                {
                    float2 strand=frac(i.uv*float2(4,2));
                    half crown=1-smoothstep(.018,.16,abs(strand.y-.66-.065*sin(6.283*strand.x)));
                    half gloss=crown*smoothstep(.18,.84,dot(n,view))*form;
                    c+=gloss*(base*.13+half3(.013,.014,.037));
                }
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                    uint lights=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lights)
                        Light lantern=GetAdditionalLight(lightIndex,i.world);
                        c+=base*lantern.color*lantern.distanceAttenuation*saturate(dot(n,lantern.direction))*.55;
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(c+_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
