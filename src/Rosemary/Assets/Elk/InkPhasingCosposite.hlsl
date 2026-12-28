#include "../common.h"
#include "../colors.h"

sampler2D Tiles : register(s0);
sampler2D Noise : register(s1);

float2 Source;
float2 PlayerCenter;

float Zoom;

float4 InnerColor;
float4 OuterColor;

float4 SolidColor;

float Distance;
float Time;

float2 WorldPosition;

VIEWPORT_SIZE(ScreenSize)
TEXTURE_SIZE(NoiseSize, 1);

#define PI (3.14159265359)
#define PIOVER2 (1.57079632679)

float Map(float value, float start1, float stop1, float start2, float stop2)
{
    value = clamp(value, start1, stop1);
    return start2 + (stop2 - start2) * ((value - start1) / (stop1 - start1));
}

float2 Rotate(float2 uv, float angle)
{
    float c = cos(angle);
    float s = sin(angle);
    
    float2 rotatedUv;
    rotatedUv.x = dot(uv, float2(c, s));
    rotatedUv.y = dot(uv, float2(-s, c));
    
    return rotatedUv;
}

// Based on the slight dreamy grain effect in Outer Wild's DLC
// Based on Paint.net's Color Dodge layer blend mode
// min(1, (dst / (1 - src)))
float3 Grain(float3 base, float2 uv, float dist)
{
    float2 noiseUv = uv;
    
    noiseUv /= NoiseSize;
    noiseUv = Rotate(noiseUv, -0.45);
    
    noiseUv.x += floor(Time * 17) * 8;
    
    noiseUv.x *= 0.04;
    noiseUv.y *= 0.94;
    
    float3 grain = tex2D(Noise, noiseUv).rgb;
    
    grain *= dist / Zoom * 1.1;
    
    grain = min(0.999, grain);
    
    grain.rg = saturate(sin(((grain.rg * 2) - 1) * PIOVER2) + pow(grain.rg, 3));
    grain.b = saturate(sin(((grain.b * 1.8) - 0.8) * PIOVER2));
    
    grain.g *= 1.05;
    
    grain *= 0.9;
    
    return (base / (1 - grain)) + (grain * 0.04);
}

float4 InkPhasingCospositeFragment(float2 uv : TEXCOORD0, float2 svPos : SV_POSITION) : COLOR0
{
    float4 tile = tex2D(Tiles, uv);
    
    float2 originalUv = tile.xy * ScreenSize;
    
    float2 pixel = 2 / Source;
    
    float4 step = float4(pixel, -pixel.y, 0);
    
    float dist = length((originalUv / Distance) - (PlayerCenter / Distance)) * 2;
    
    float threshold = 0.5; // saturate((dist * 0.5f)) + 0.001;
    
    bool center = tile.a < threshold;
    
    bool left = tex2D(Tiles, uv - step.xw).a < threshold;
    bool right = tex2D(Tiles, uv + step.xw).a < threshold;
    
    bool up = tex2D(Tiles, uv - step.wy).a < threshold;
    bool down = tex2D(Tiles, uv + step.wy).a < threshold;
    
    float edge = !center * (left + right + up + down);
    
    float4 base = float4(SolidColor.rgb * Map(tile.z, 0, 1, 0.35, 1.4), 1);
    base.rgb = Grain(base.rgb, svPos, dist);
    
    float interpolator = saturate(1 - pow(dist * 2, 1.3));
    
    float4 outline = OklabLerp(OuterColor, InnerColor, interpolator) * saturate(edge);
    outline *= Map(dist, 0.57, 0.6, 1, 0);
    
    return base + outline;
}

BEGIN_TECHNIQUE(Technique1)
    BEGIN_PASS(InkPhasingCospositeShader)         
        PIXEL_SHADER(compile ps_3_0 InkPhasingCospositeFragment())          
    END_PASS
END_TECHNIQUE
