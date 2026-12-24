// Tuba WinUI 3 owned-texture optical lens.
// SDF normal, Snell-law edge profile, and seven wavelength taps are adapted
// from Luckyelysia/LiquidGlassWinUI Effects/Shaders/LiquidGlass.hlsl
// (blob 86f2f64ed495a8fc2d8d7e58339f6e7c9e5b7ef8, MIT, copyright 2026 luckyelysia).
// Uses Microsoft's documented Direct2D shader linking; no private composition hook.
#define D2D_INPUT_COUNT 1
#define D2D_INPUT0_COMPLEX
#define D2D_REQUIRES_SCENE_POSITION
#include "d2d1effecthelpers.hlsli"

float2 PixelSize;
float Radius;
float EdgeWidth;
float BendPixels;
float DispersionPixels;
float RefIndex;
float Enabled;

D2D_PS_ENTRY(main)
{
    float2 p=D2DGetScenePosition().xy-PixelSize*0.5;
    float2 halfSize=PixelSize*.5;
    float radius=min(Radius,min(halfSize.x,halfSize.y));
    float2 q=abs(p)-(halfSize-radius);
    float2 corner=max(q,0);
    float d=length(corner)+min(max(q.x,q.y),0)-radius;
    float depth=max(0,-d);
    float4 original=D2DGetInput(0);
    // Exact identity in the interior. Only the rounded meniscus displaces pixels.
    if(Enabled<0.5 || depth>=EdgeWidth)return original;

    float2 normal;
    if(dot(corner,corner)>0.0001)normal=normalize(corner)*sign(p);
    else {
        float blend=smoothstep(-2.0,2.0,q.x-q.y);
        normal=normalize(float2(blend,1-blend))*sign(p);
    }

    // Snell's-law bending decreases continuously to zero inside the lens.
    float rim=saturate(1-depth/max(EdgeWidth,1.0));
    float incident=asin(min(.982,rim*rim));
    float transmitted=asin(sin(incident)/max(RefIndex,1.001));
    float displacement=min(BendPixels,tan(incident-transmitted)*BendPixels*.72);
    float2 shift=-normal*displacement;
    // Seven weighted spectral taps along the analytic local normal.
    float2 chroma=-normal*DispersionPixels*pow(rim,1.5);
    float4 r0=D2DSampleInputAtOffset(0,shift+chroma);
    float4 r1=D2DSampleInputAtOffset(0,shift+chroma*(2.0/3.0));
    float4 r2=D2DSampleInputAtOffset(0,shift+chroma*(1.0/3.0));
    float4 g0=D2DSampleInputAtOffset(0,shift);
    float4 b2=D2DSampleInputAtOffset(0,shift-chroma*(1.0/3.0));
    float4 b1=D2DSampleInputAtOffset(0,shift-chroma*(2.0/3.0));
    float4 b0=D2DSampleInputAtOffset(0,shift-chroma);
    float3 rgb=float3(.52*r0.r+.31*r1.r+.17*r2.r,
        .18*r2.g+.64*g0.g+.18*b2.g,
        .52*b0.b+.31*b1.b+.17*b2.b);
    // Direct2D image effects consume and produce premultiplied pixels.
    float a=max(g0.a,max(r0.a,b0.a));
    return float4(min(saturate(rgb),a),a);
}
