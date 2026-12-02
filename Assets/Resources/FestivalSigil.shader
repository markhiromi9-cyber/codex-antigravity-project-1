Shader "CrimsonKagura/FestivalSigil"
{
    Properties { [HDR] _Ink("Seal ink",Color)=(1,1,1,1) }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
            CBUFFER_END
            struct Attr {float3 pos:POSITION;half4 col:COLOR;};
            struct Vary {float4 pos:SV_POSITION;half ink:COLOR;};
            Vary vert(Attr i)
            {
                float3 center=TransformObjectToWorld(float3(0,0,0));
                float3 p=center+UNITY_MATRIX_V[0].xyz*i.pos.x+UNITY_MATRIX_V[1].xyz*i.pos.y;
                Vary o;o.pos=TransformWorldToHClip(p);o.ink=i.col.r;return o;
            }
            half4 frag(Vary i):SV_Target{return half4(_Ink.rgb*i.ink,.91);}
            ENDHLSL
        }
    }
}
