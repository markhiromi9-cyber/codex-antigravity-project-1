Shader "CrimsonKagura/FestivalAir"
{
    Properties { _Halo("Lantern halo",Float)=0 [HDR] _Tint("Scattered light",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-15" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; half _Halo;
            CBUFFER_END
            struct Attr {float3 pos:POSITION;float4 span:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION;float4 shape:TEXCOORD0;};
            Vary vert(Attr i)
            {
                float3 p=TransformObjectToWorld(i.pos);
                float3 view=GetWorldSpaceNormalizeViewDir(p);
                float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
                if(_Halo>.5) p+=(right*i.span.x+up*(2*i.span.y-1))*i.span.z + view*.58;
                else {
                    float3 side=cross(normalize(float3(.46,-1,.31)),view);
                    p+=side*rsqrt(max(.01,dot(side,side)))*i.span.x*i.span.z;
                }
                Vary o;o.pos=TransformWorldToHClip(p);o.shape=float4(i.span.xy,i.span.w,-TransformWorldToView(p).z);return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
                float fade=saturate((scene-i.shape.w)*(_Halo>.5?3.6:.78));
                float amount;
                if(_Halo>.5)
                {
                    float r=length(float2(i.shape.x,i.shape.y*2-1));
                    amount=.42*exp2(-7.8*r*r)*smoothstep(1,.16,r);
                }
                else
                {
                    float x=i.shape.x,t=i.shape.y;
                    float stripes=.43+.57*pow(.5+.5*sin(17*x+1.7*sin(11*x+i.shape.z)+i.shape.z),3);
                    amount=(.083+.02*sin(i.shape.z*4.8))*stripes*pow(saturate(1-x*x),3)*smoothstep(0,.22,t)*smoothstep(1,.69,t);
                }
                return half4(_Tint.rgb*(amount*fade),0);
            }
            ENDHLSL
        }
    }
}
