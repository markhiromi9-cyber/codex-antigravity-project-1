Shader "CrimsonKagura/EmbroideredMoon"
{
    Properties { _Phase ("Eclipse phase",Range(0,2))=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Phase;
            CBUFFER_END
            struct Vertex {float4 position:POSITION;float3 normal:NORMAL;};
            struct Varyings {float4 position:SV_POSITION;float3 normal:TEXCOORD0;float3 world:TEXCOORD1;};
            Varyings vert(Vertex v)
            {
                Varyings o;o.position=TransformObjectToHClip(v.position.xyz);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.world=TransformObjectToWorld(v.position.xyz);return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(15.73,87.19)))*14759.91);}
            float cloud(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.normal);
                float2 p=n.xy*3.2+float2(n.z*.8,1.3);
                float relief=.54*cloud(p*1.3)+.3*cloud(p*3.7)+.13*cloud(p*9)+.03*cloud(p*33);
                float seas=smoothstep(.37,.59,relief);
                float key=saturate(dot(n,normalize(float3(-.25,.50,-.82)))*.5+.5);
                float halo=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world))),3.1);
                half3 base=lerp(half3(.55,.125,.19),half3(1.15,.61,.52),seas);
                if(_Phase>.5)base=lerp(half3(.39,.067,.13),half3(.96,.33,.24),seas);
                if(_Phase>1.5)base=lerp(half3(.62,.61,.86),half3(1.15,1.06,.92),seas);
                return half4(base*(1.05+.82*key)+half3(.68,.32,.22)*halo,1);
            }
            ENDHLSL
        }
    }
}
