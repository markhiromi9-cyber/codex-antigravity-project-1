#ifndef KAGURA_FESTIVAL_SURFACE_INCLUDED
#define KAGURA_FESTIVAL_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// A derivative basis also handles the hand-projected lacquer motifs, which have no mesh tangents.
float3 PigmentNormal(float3 n, float3 world, float2 uv, half3 normalTS)
{
    float3 dx=ddx(world), dy=ddy(world);
    float2 du=ddx(uv), dv=ddy(uv);
    float3 across=cross(dy,n), along=cross(n,dx);
    float3 t=across*du.x+along*dv.x, b=across*du.y+along*dv.y;
    float inverseLength=rsqrt(max(max(dot(t,t),dot(b,b)),1.e-12));
    return normalize(n*normalTS.z+(t*normalTS.x+b*normalTS.y)*inverseLength);
}

float4 FestivalShadowCoord(float3 world)
{
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        return ComputeScreenPos(TransformWorldToHClip(world));
    #else
        return TransformWorldToShadowCoord(world);
    #endif
}

half3 LacquerSpecular(half3 n, half3 view, half3 light, half roughness, half3 f0)
{
    half3 h=SafeNormalize(view+light);
    float nh=saturate(dot(n,h)), nl=saturate(dot(n,light)), nv=max(.045,saturate(dot(n,view)));
    float alpha=max(.043,roughness*roughness), a2=alpha*alpha;
    float d=nh*nh*(a2-1)+1;
    float distribution=a2/(PI*d*d+.00001);
    float gv=nl*sqrt(nv*nv*(1-a2)+a2);
    float gl=nv*sqrt(nl*nl*(1-a2)+a2);
    float3 fresnel=f0+(1-f0)*Pow4(1-saturate(dot(view,h)))*(1-saturate(dot(view,h)));
    return min(4.0,distribution*.5*nl/max(.006,gv+gl))*fresnel;
}

half4 FestivalEncodedNormal(float3 normal)
{
    normal=normalize(normal);
    #ifdef _GBUFFER_NORMALS_OCT
        float2 oct=PackNormalOctQuadEncode(normal);
        return half4(PackFloat2To888(saturate(.5+.5*oct)),0);
    #else
        return half4(normal,0);
    #endif
}

struct FestivalVertex
{
    float3 pos:POSITION;
    float3 normal:NORMAL;
    float4 tangent:TANGENT;
    float4 dye:COLOR;
    float2 uv:TEXCOORD0;
    float4 smoothBasis:TEXCOORD1;
};

struct FestivalDepth
{
    float4 clip:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float2 uv:TEXCOORD2;
    float3 local:TEXCOORD3;
};

FestivalDepth FestivalDepthVertex(FestivalVertex v)
{
    FestivalDepth o;
    o.world=TransformObjectToWorld(v.pos); o.clip=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(v.normal); o.uv=v.uv; o.local=v.pos;
    return o;
}

float3 _LightDirection, _LightPosition;
FestivalDepth FestivalCasterVertex(FestivalVertex v)
{
    FestivalDepth o=FestivalDepthVertex(v);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 light=normalize(_LightPosition-o.world);
    #else
        float3 light=_LightDirection;
    #endif
    o.clip=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,light)));
    return o;
}

struct FestivalOutline
{
    float4 clip:SV_POSITION;
    float3 local:TEXCOORD0;
    half coverage:TEXCOORD1;
    half3 ink:COLOR;
    half fog:TEXCOORD2;
};

FestivalOutline ExpandPigmentEdge(FestivalVertex v, float width, half3 ink)
{
    FestivalOutline o;
    float3 n=v.normal;
    if(v.smoothBasis.w>.5)
    {
        if(v.smoothBasis.w<1.5)
        {
            float3 t=v.tangent.xyz;
            n=t*v.smoothBasis.x+cross(v.normal,t)*v.tangent.w*v.smoothBasis.y+v.normal*v.smoothBasis.z;
        }
        else n=v.smoothBasis.xyz;
    }
    float3 viewNormal=TransformWorldToViewDir(TransformObjectToWorldNormal(n),true);
    o.clip=TransformObjectToHClip(v.pos);
    float2 projected=viewNormal.xy*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11)*_ScaledScreenParams.xy;
    // Constant pixel width up close, gentler line work at gameplay distance.
    float pixels=width*clamp(_ScaledScreenParams.y/1080.0,.60,1.65)*lerp(1,.45,smoothstep(2.0,12.0,o.clip.w));
    o.clip.xy+=projected*rsqrt(max(dot(projected,projected),1.e-8))*pixels*(2.0/_ScaledScreenParams.xy)*o.clip.w;
    o.coverage=v.smoothBasis.w<-.5?0:1; o.local=v.pos; o.ink=ink; o.fog=ComputeFogFactor(o.clip.z);
    return o;
}
#endif