Shader "CrimsonKagura/OfudaInk"
{
    Properties { [MainTexture] _MainTex ("Block print", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Ink { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float fog:TEXCOORD1; };
            Ink vert(Vertex v)
            {
                Ink o;
                float3 p=v.pos.xyz;
                float phase=GetObjectToWorldMatrix()._m03*1.7;
                p.z+=.076*(1-v.uv.y)*sin(_Time.y*2.6+phase+v.uv.y*2.4);
                o.pos=TransformObjectToHClip(p);o.uv=v.uv;o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(Ink i):SV_Target
            {
                half3 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                return half4(MixFog(ink*(.78+.22*i.uv.y),i.fog),1);
            }
            ENDHLSL
        }
    }
}
