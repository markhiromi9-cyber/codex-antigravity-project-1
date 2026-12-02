Shader "CrimsonKagura/Painted foliage"
{
    Properties
    {
        _Surface("Botanical painting", 2D) = "white" {}
        _EmissionColor("Lantern glow", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_Surface);
        SAMPLER(sampler_Surface);
        CBUFFER_START(UnityPerMaterial)
        half4 _EmissionColor;
        CBUFFER_END
        struct Branch { float3 position:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Leaf
        {
            float4 position:SV_POSITION;
            float2 uv:TEXCOORD0;
            float3 world:TEXCOORD1;
            half3 ink:COLOR;
            half fog:TEXCOORD2;
        };
        Leaf vert(Branch v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Leaf o;
            o.world=TransformObjectToWorld(v.position);
            float flutter=sin(_Time.y*1.36+o.world.z*.73+o.world.y*.27)*.028;
            o.world.x+=flutter*v.uv.y*v.uv.y;
            o.position=TransformWorldToHClip(o.world);
            o.uv=v.uv;
            o.ink=v.tint.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                o.ink=SRGBToLinear(o.ink);
            #endif
            o.fog=ComputeFogFactor(o.position.z);
            return o;
        }
        half4 paint(float2 uv)
        {
            half4 sampleColor=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,uv);
            clip(sampleColor.a-.44);
            return sampleColor;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            half4 frag(Leaf i):SV_Target
            {
                half4 s=paint(i.uv);
                half sun=GetMainLight(TransformWorldToShadowCoord(i.world)).shadowAttenuation;
                half3 col=s.rgb*lerp(i.ink,half3(1,1,1),.33)*(.73+.25*sun);
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment shadow
            half4 shadow(Leaf i):SV_Target { paint(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment depth
            half4 depth(Leaf i):SV_Target { paint(i.uv); return 0; }
            ENDHLSL
        }
    }
}
