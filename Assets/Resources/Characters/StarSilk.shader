Shader "CrimsonKagura/StarSilk"
{
    Properties
    {
        [NoScaleOffset] _Pattern ("Embroidered pigment", 2D)="black" {}
        [NoScaleOffset] _NormalMap ("Woven and engraved relief", 2D)="bump" {}
        [NoScaleOffset] _ILM ("Metal, gloss, crease visibility, material ID", 2D)="white" {}
        [NoScaleOffset] _FaceMap ("Portrait", 2D)="black" {}
        [NoScaleOffset] _FaceSDF ("Directional face, eyelid, iris, eye region", 2D)="black" {}
        _FacePaint ("Portrait surface", Float)=0
        _Blink ("Closed eyelid", Range(0,1))=0
        _Expression ("Hurt to determined", Range(-1,1))=0
        _EyeAim ("Eye offset", Vector)=(0,0,0,0)
        _OutlineWidth ("Ink width in pixels at 1080p", Range(0,4))=1.28
        [HDR] _EmissionColor ("Impact flash", Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "FestivalSurface.hlsl"
        TEXTURE2D(_Pattern); SAMPLER(sampler_Pattern);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        TEXTURE2D(_ILM); SAMPLER(sampler_ILM);
        TEXTURE2D(_FaceMap); SAMPLER(sampler_FaceMap);
        TEXTURE2D(_FaceSDF); SAMPLER(sampler_FaceSDF);
        CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor, _EyeAim;
            float _FacePaint, _OutlineWidth, _Blink, _Expression;
        CBUFFER_END

        float3 SilkNormal(float3 geom, float3 world, float2 uv)
        {
            float3 n=normalize(geom);
            half3 relief=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv),.46);
            return PigmentNormal(n,world,uv,relief);
        }
        ENDHLSL
        Pass
        {
            Name "SilkForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SilkVertex
            #pragma fragment SilkFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            struct SilkSurface
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 dye:COLOR;
                float2 uv:TEXCOORD2;
                half fog:TEXCOORD3;
                half3 lanterns:TEXCOORD4;
                float3 local:TEXCOORD5;
            };
            SilkSurface SilkVertex(FestivalVertex v)
            {
                SilkSurface o;
                o.world=TransformObjectToWorld(v.pos); o.local=v.pos;
                o.clip=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv; o.dye=v.dye.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.dye=SRGBToLinear(o.dye);
                #endif
                o.fog=ComputeFogFactor(o.clip.z);
                o.lanterns=VertexLighting(o.world,o.normal);
                return o;
            }
            half IrisGlint(float2 uv,float2 center,float2 radii)
            {
                float2 d=(uv-center)/radii;
                return 1-smoothstep(.72,1.05,dot(d,d));
            }
            void PaintPortrait(float3 local,float3 n,float3 view,float3 light,inout half3 pigment,
                inout half band,out half3 reflected)
            {
                reflected=0;
                float2 uv=float2(.5-local.x/.78,(local.y-1.20)/.72);
                half front=smoothstep(.032,.115,local.z);
                half3 lightOS=TransformWorldToObjectDir(light,true);
                float2 key=lightOS.xz/max(length(lightOS.xz),.001);
                // The threshold is authored looking into the head, with the key on the model's +X side.
                float2 sdfUV=float2(key.x<0 ? 1-uv.x : uv.x,uv.y);
                half th=SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,sdfUV).r;
                half angle=acos(clamp(key.y,-1,1))/PI;
                half mask=smoothstep(angle-.051,angle+.051,th+.042*lightOS.y);
                band=lerp(band,mask,front);
                float4 features=SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,uv);
                float2 center=uv.x<.5?float2(.309,.482):float2(.687,.488);
                float inner=(uv.x-center.x)*(uv.x<.5?1:-1);
                float2 paintedUV=uv;
                // The lids compress around their closing line. A hand-shaped lash replaces the iris at closure.
                float eye=features.a;
                float closing=saturate(_Blink+max(-_Expression,0)*.13);
                float pivot=center.y-.037;
                float brow=smoothstep(center.y+.077,center.y+.13,uv.y)*(1-smoothstep(center.y+.178,center.y+.205,uv.y));
                paintedUV.y+=_Expression*(inner*.10+.003)*brow;
                float3 viewOS=TransformWorldToObjectDir(view,true);
                float2 gaze=clamp(viewOS.xy*.0045+_EyeAim.xy*.008,-.009,.009);
                paintedUV+=features.b*gaze;
                half4 paint=SAMPLE_TEXTURE2D(_FaceMap,sampler_FaceMap,paintedUV);
                half3 painted=lerp(pigment,paint.rgb,paint.a);
                if(closing>.002 && eye>.001)
                {
                    // Sample only eye ink from the compressed image. Nose paint and brows
                    // remain at their authored positions even on a fully closed lid.
                    float2 lidUV=paintedUV;
                    lidUV.y=pivot+(paintedUV.y-pivot)/max(.20,1-.80*closing);
                    half4 lid=SAMPLE_TEXTURE2D(_FaceMap,sampler_FaceMap,lidUV);
                    lid.a*=SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,lidUV).a;
                    half3 compressed=lerp(pigment,lid.rgb,lid.a);
                    half3 closed=lerp(pigment,half3(.13,.055,.089),features.g);
                    painted=lerp(painted,lerp(compressed,closed,smoothstep(.33,.91,closing)),eye);
                }
                pigment=lerp(pigment,painted,front);
                float2 sparkle=center+float2(-.013,.046)+viewOS.xy*.012+lightOS.xy*.008;
                half gleam=IrisGlint(uv,sparkle,float2(.015,.019))+.55*IrisGlint(uv,sparkle+float2(.030,-.018),float2(.004,.005));
                reflected=(half3(1.16,.97,.76)*gleam+.05*half3(.52,.73,1)*pow(1-saturate(dot(n,view)),3))
                    *features.b*front*(1-closing);
            }
            half4 SilkFragment(SilkSurface i):SV_Target
            {
                half4 ilm=SAMPLE_TEXTURE2D(_ILM,sampler_ILM,i.uv);
                half4 paint=SAMPLE_TEXTURE2D(_Pattern,sampler_Pattern,i.uv);
                bool plain=i.uv.x<.25 && i.uv.y>=.5;
                half skin=plain && i.dye.r>.48 && i.dye.g>.28 && i.dye.b>.19 && i.dye.b>i.dye.g*.66 ? 1:0;
                if(_FacePaint>.5) skin=1;
                half hair=1-smoothstep(.06,.18,abs(ilm.a-.75));
                half silk=1-smoothstep(.08,.20,abs(ilm.a-.25));
                half leather=smoothstep(.85,.97,ilm.a);
                half brightMetal=plain?smoothstep(.11,.27,i.dye.g-i.dye.b)*smoothstep(.40,.72,i.dye.r):0;
                half metal=max(ilm.r,brightMetal);
                half3 base=lerp(i.dye,paint.rgb,paint.a*lerp(1,.35,hair)*(1-_FacePaint));
                float3 n=SilkNormal(i.normal,i.world,i.uv);
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(FestivalShadowCoord(i.world));
                half nl=dot(n,sun.direction);
                half band=smoothstep(-.12,.11,nl);
                half3 cornea=0;
                if(_FacePaint>.5) PaintPortrait(i.local,n,view,sun.direction,base,band,cornea);
                half key=band*sun.shadowAttenuation;
                AmbientOcclusionFactor ao=CreateAmbientOcclusionFactor(GetNormalizedScreenSpaceUV(i.clip),ilm.b);
                half shape=.5+.5*n.y;
                half3 night=lerp(half3(.24,.26,.44),half3(.44,.47,.63),shape);
                half3 skinShade=lerp(half3(.55,.31,.35),half3(.80,.57,.55),shape);
                half3 dark=lerp(night,skinShade,skin);
                half3 lit=lerp(half3(.90,.89,1.02),half3(1.18,1.02,.94),skin)+sun.color*.14;
                half3 color=base*lerp(dark*lerp(.34,1,ao.indirectAmbientOcclusion),lit*ao.directAmbientOcclusion,key);
                half border=(1-smoothstep(.02,.31,abs(key-.44)))*skin;
                color+=base*half3(.27,.049,.026)*border;
                half rough=lerp(.60,.18,saturate(ilm.g*metal));
                half3 gold=lerp(half3(.63,.32,.095),base*.8+.16,.55);
                color+=LacquerSpecular(n,view,sun.direction,rough,gold)*metal*sun.color*sun.shadowAttenuation;
                half3 h=SafeNormalize(view+sun.direction);
                // The authored hair UV runs from shoulder to tip. Use its cross-strand derivative for anisotropy.
                float2 chart=frac(i.uv*float2(4,2));
                float3 worldX=ddx(i.world), worldY=ddy(i.world);
                float2 du=ddx(i.uv),dv=ddy(i.uv);
                float3 fibre=SafeNormalize(worldY*du.x-worldX*dv.x);
                half strandDot=dot(fibre,h);
                half anisotropy=pow(saturate(1-strandDot*strandDot),lerp(16,42,hair));
                half sheen=pow(1-saturate(dot(n,view)),2);
                color+=(base*.32+half3(.085,.060,.10))*(anisotropy*.6+sheen*.55)*silk*key;
                half first=1-smoothstep(.016,.12,abs(chart.y-.62-.10*dot(n,h)-.05*sin(chart.x*2*PI)));
                half second=1-smoothstep(.012,.066,abs(chart.y-.47-.08*dot(n,h)-.054*sin(chart.x*2*PI+1)));
                color+=(base*.5+half3(.13,.105,.25))*(.74*first+.38*second)*hair*(.28+.72*anisotropy)*(.33+.67*key);
                color+=hair*half3(.11,.047,.15)*sheen*(1-chart.y);
                half varnish=pow(saturate(dot(n,h)),34)*leather*.23;
                half edge=pow(1-saturate(dot(n,view)),3.2)*smoothstep(-.45,.44,nl);
                color+=varnish+edge*(base*.19+lerp(half3(.058,.06,.14),half3(.10,.052,.06),skin));
                float2 embroidery=i.uv*float2(900,490);
                float cell=frac(sin(dot(floor(embroidery),float2(3.274,7.127)))*14469.18);
                float2 speck=frac(embroidery)-.5;
                float aa=saturate(1-max(fwidth(embroidery.x),fwidth(embroidery.y))*.6);
                color+=half3(1.2,.63,.17)*smoothstep(.92,1,cell)*(1-smoothstep(.015,.09,dot(speck,speck)))
                    *metal*pow(saturate(dot(n,h)),16)*aa;
                color+=base*i.lanterns*.68;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        half nlLamp=saturate(dot(n,lamp.direction)*.76+.24);
                        color+=lamp.color*lamp.distanceAttenuation*(base*nlLamp*.71+
                            LacquerSpecular(n,view,lamp.direction,rough,gold)*metal*.76);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(color+cornea+_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FestivalDepthVertex
            #pragma fragment SilkNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            void SilkNormals(FestivalDepth i, out half4 normal:SV_Target0
                #if defined(_WRITE_RENDERING_LAYERS)
                , out uint layers:SV_Target1
                #endif
                )
            {
                normal=FestivalEncodedNormal(SilkNormal(i.normal,i.world,i.uv));
                #if defined(_WRITE_RENDERING_LAYERS)
                    layers=EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "InkOutline"
            Tags { "LightMode"="KaguraOutline" }
            Cull Front ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SilkEdge
            #pragma fragment SilkInk
            #pragma multi_compile_fog
            FestivalOutline SilkEdge(FestivalVertex v)
            {
                half skin=smoothstep(.78,.96,v.dye.r)*smoothstep(.56,.83,v.dye.g);
                half faceLine=lerp(1,.47,_FacePaint);
                return ExpandPigmentEdge(v,_OutlineWidth*faceLine,lerp(half3(.037,.028,.085),half3(.18,.074,.081),skin));
            }
            half4 SilkInk(FestivalOutline i):SV_Target { clip(i.coverage-.5); return half4(MixFog(i.ink,i.fog),1); }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack Off
}
