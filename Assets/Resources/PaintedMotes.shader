Shader "CrimsonKagura/PaintedMotes"
{
    Properties { _Petal ("Petal silhouette", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Petal;
            CBUFFER_END
            struct Attr { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Mote { float4 vertex:SV_POSITION; half4 color:COLOR; float2 p:TEXCOORD0; };
            Mote vert(Attr v)
            {
                Mote o;o.vertex=TransformObjectToHClip(v.vertex.xyz);
                o.color=v.color;o.p=2*v.uv-1;return o;
            }
            half4 frag(Mote i):SV_Target
            {
                float2 p=i.p;
                half3 col=i.color.rgb;
                float shape;
                if (_Petal > .5)
                {
                    // A bifurcated cherry petal, folded along its curved central vein.
                    float y=saturate((p.y+.85)/1.65);
                    float center=.19*sin(3*y)-.07;
                    float width=.62*pow(max(.001,sin(PI*y)),.78)*lerp(.6,1.1,y);
                    float notch=.14*smoothstep(.27,0,abs(p.x-center));
                    shape=max(abs(p.x-center)-width,max(-.85-p.y,p.y-(.81-notch)));
                    col*=.75+.25*saturate((p.x-center)*3+.5);
                }
                else
                {
                    float2 a=abs(p);
                    shape=sqrt(a.x)+sqrt(a.y)-.97;
                    col*=1.28+.56*saturate(1-3*length(p));
                }
                float edge=max(.008,fwidth(shape));
                return half4(col,i.color.a*(1-smoothstep(-edge,edge,shape)));
            }
            ENDHLSL
        }
    }
}
