Shader "CrimsonKagura/SpiritRibbon"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 position:POSITION; half4 color:COLOR; };
            struct Varyings { float4 position:SV_POSITION; half4 color:COLOR; };
            Varyings vert(Attributes v){Varyings o;o.position=TransformObjectToHClip(v.position);o.color=v.color;return o;}
            half4 frag(Varyings i):SV_Target { return half4(i.color.rgb*2.5,i.color.a); }
            ENDHLSL
        }
    }
}
