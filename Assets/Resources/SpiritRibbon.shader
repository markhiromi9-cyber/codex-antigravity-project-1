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
            struct Attributes { float3 position:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 position:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings vert(Attributes v){Varyings o;o.position=TransformObjectToHClip(v.position);o.color=v.color;o.uv=v.uv;return o;}
            half4 frag(Varyings i):SV_Target
            {
                float time=saturate(i.uv.x),blade=i.uv.y;
                float rim=.97-.16*pow(1-time,1.6);
                float primary=exp2(-abs(blade-rim)*63);
                float inner=exp2(-abs(blade-rim+.17+.10*(1-time))*52);
                float wash=saturate(1-abs(blade-rim+.09)*5);
                float ink=smoothstep(0,.18,time)*(.16*wash+.98*primary+.42*inner);
                return half4(lerp(i.color.rgb,half3(.92,2.45,2.8),primary)*1.8,ink*i.color.a);
            }
            ENDHLSL
        }
    }
}
