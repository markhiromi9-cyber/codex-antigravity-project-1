Shader "CrimsonKagura/ShrineDusk"
{
    Properties { _Zenith("Zenith",Color)=(.16,.2,.35,1) _Horizon("Horizon",Color)=(.12,.13,.22,1) _Nadir("Ground",Color)=(.16,.11,.14,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Sky { float4 position:SV_POSITION; float3 direction:TEXCOORD0; };
            half4 _Zenith,_Horizon,_Nadir;
            Sky vert(float3 pos:POSITION){Sky o;o.position=TransformObjectToHClip(pos);o.direction=pos;return o;}
            half4 frag(Sky i):SV_Target
            {
                float y=normalize(i.direction).y;
                return lerp(lerp(_Horizon,_Nadir,saturate(-2*y)),_Zenith,smoothstep(0,.7,y));
            }
            ENDHLSL
        }
    }
}
