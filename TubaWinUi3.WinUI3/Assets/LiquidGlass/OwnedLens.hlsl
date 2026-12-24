// Tuba WinUI 3 owned-texture optical lens.
// Rounded SDF normal and Snell-law edge profile adapted from
// Luckyelysia/LiquidGlassWinUI Effects/Shaders/LiquidGlass.hlsl (MIT,
// blob 86f2f64ed495a8fc2d8d7e58339f6e7c9e5b7ef8, copyright 2026 luckyelysia).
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
    float2 scene=D2DGetScenePosition().xy;
    float2 p=scene-PixelSize*0.5;
    float2 halfSize=PixelSize*.5;
    float radius=min(Radius,min(halfSize.x,halfSize.y));
    float2 q=abs(p)-(halfSize-radius);
    float2 corner=max(q,0);
    float len=length(corner);
    float d=len+min(max(q.x,q.y),0)-radius;
    float depth=max(0,-d);
    float4 original=D2DGetInput(0);
    // Exact identity in the interior. Only the rounded meniscus displaces pixels.
    if(Enabled<0.5 || depth>=EdgeWidth)return original;

    // The two SDF gradient branches meet smoothly rather than jumping from a
    // blend to an axis at a straight/rounded-corner join. At symmetric axes
    // the sign also changes continuously to avoid a one-pixel direction seam.
    float soft=max(1.5,Radius*.10);
    float blend=smoothstep(-soft,soft,q.x-q.y);
    float2 inner=float2(blend,1-blend);
    float2 outer=corner/max(len,.0001);
    float2 n=lerp(inner,outer,smoothstep(0,soft,len))*p/max(abs(p),1);
    float2 normal=n/max(length(n),.0001);

    float rim=saturate(1-depth/max(EdgeWidth,1.0));
    float incident=asin(min(.982,rim*rim));
    float transmitted=asin(sin(incident)/max(RefIndex,1.001));
    float displacement=min(BendPixels,tan(incident-transmitted)*BendPixels*.72);
    float2 shift=-normal*displacement;
    // Sample the entire premultiplied RGB pixel at ONE physical bend position.
    // This keeps source hues and alpha coherent even across a black/white edge.
    // The previous seven taps used up to ten physical pixels of spectral spread;
    // such a split invents wide purple/green blocks on high contrast wallpaper.
    // Keep all offsets within the actual aligned texture, including small cards.
    float2 lo=.5-scene,hi=max(.5,PixelSize-.5)-scene;
    shift=clamp(shift,lo,hi);
    float4 ray=D2DSampleInputAtOffset(0,shift);
    // Near-achromatic clear glass: at most a fraction of one physical pixel,
    // source-saturation gated, and bounded to one 8-bit code of hue correction.
    // Neutral sources never acquire any false colour; alpha is NOT combined
    // across different ray positions. In premultiplied format rgb <= alpha.
    float saturation=max(ray.r,max(ray.g,ray.b))-min(ray.r,min(ray.g,ray.b));
    float2 chroma=-normal*DispersionPixels*rim*rim;
    float4 red=D2DSampleInputAtOffset(0,clamp(shift+chroma,lo,hi));
    float4 blue=D2DSampleInputAtOffset(0,clamp(shift-chroma,lo,hi));
    float3 delta=float3(red.r-ray.r,0,blue.b-ray.b);
    float limit=ray.a/255.0;
    float3 rgb=ray.rgb+clamp(delta*.04,-limit,limit)*saturate(saturation*8);
    return float4(clamp(rgb,0,ray.a),ray.a);
}
