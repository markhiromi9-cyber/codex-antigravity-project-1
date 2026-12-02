Shader "CrimsonKagura/ShrineDusk"
{
    Properties
    {
        [NoScaleOffset] _Panorama("Painted mountains and clouds",2D)="white"{}
        _Zenith("Zenith",Color)=(.16,.2,.35,1)
        _Horizon("Horizon",Color)=(.12,.13,.22,1)
        _Nadir("Ground",Color)=(.16,.11,.14,1)
    }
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
            TEXTURE2D(_Panorama);
            SAMPLER(sampler_Panorama);
            Sky vert(float3 pos:POSITION){Sky o;o.position=TransformObjectToHClip(pos);o.direction=pos;return o;}
            half4 frag(Sky i):SV_Target
            {
                float3 d=normalize(i.direction);
                float longitude=frac(atan2(d.x,d.z)/(2*PI)+.56);
                float elevation=asin(clamp(d.y,-1,1));
                float latitude=.19+elevation*.91;
                float v=clamp(latitude,.002,.998);
                // Crossfade the overlapping ends of the painted strip at the meridian.
                float u=lerp(.035,1,longitude);
                half3 sky=SAMPLE_TEXTURE2D(_Panorama,sampler_Panorama,float2(u,v)).rgb;
                if(u>.965)
                {
                    float t=(u-.965)/.035;
                    half3 other=SAMPLE_TEXTURE2D(_Panorama,sampler_Panorama,float2(t*.035,v)).rgb;
                    sky=lerp(sky,other,smoothstep(0,1,t));
                }
                sky=lerp(_Nadir.rgb,sky,smoothstep(-.33,.035,latitude));
                sky=lerp(sky,_Zenith.rgb,smoothstep(.86,1.32,latitude));
                return half4(sky*half3(.55,.55,.71),1);
            }
            ENDHLSL
        }
    }
}
