#include "../common.h"
#include "../colors.h"

sampler2D Texture : register(s0);

float4 Source;
float2 PlayerCenter;

float Scale;
float Intensity;
float Time;

float2 WorldPosition;

float Distance;

#define COUNT (7.0)

VIEWPORT_SIZE(ScreenSize)

float2 ToUv(float2 sv)
{
    return (-Source.xy + sv) / Source.zw;
}

float Hash(float3 p)
{
    return frac(sin(1e3 * dot(p, float3(1, 57, -13.7))) * 4375.5453);
}

float noise3(float3 x)
{
    float3 p = floor(x);
    float3 f = frac(x);

    f = f * f * (3 - 2 * f);
    
    float2 step = float2(1, 0);
    
    return lerp(lerp(lerp(Hash(p + step.yyy), Hash(p + step.xyy), f.x),
                    lerp(Hash(p + step.yxy), Hash(p + step.xxy), f.x), f.y),
                lerp(lerp(Hash(p + step.yyx), Hash(p + step.xyx), f.x),
                    lerp(Hash(p + step.yxx), Hash(p + step.xxx), f.x), f.y), f.z);
}

float Noise(float2 uv)
{
    return (noise3(float3(uv, Time * 0.1198)) + noise3(float3(uv + 11.3, -Time * 0.4145))) * 0.5;
}

// Based on https://www.shadertoy.com/view/ldsyD7
// I believe the general idea is sloping the uv towards the bright spots by
// iterating and using the derivatives of each pixel to 'spiral' towards the center.

float4 InkPhasingSwirlFragment(float2 uv : TEXCOORD0, float2 svPos : SV_POSITION) : COLOR0
{
    float step = 1 / COUNT;
    
    float minRes = min(ScreenSize.x, ScreenSize.y);
    
    float2 p = svPos / (Scale * minRes);
    
    float2 world = WorldPosition / (Scale * minRes);
    
    float dist = length((svPos / Distance) - (PlayerCenter / Distance)) * 2;
    
    dist = saturate(pow(dist, 2));
    
    float4 accumulated = 0;
    float2 d = 0;
    float2 curUv = 0;
    float t = 0;
    
    float mult = (1 / Scale) * (1 / minRes);
    
    for (float i = 0; i < 1; i += step)
    {
        float2 noiseUv = (p + world) * 2;
    
        t = Noise(noiseUv);
    	
        d = float2(
            ddx(t),
            ddy(t)
        
        	//t - Noise(noiseUv - float2(1, 0) * mult),
        	//t - Noise(noiseUv - float2(0, 1) * mult)
        );
    	
        d = float2(-d.y, d.x);
        
        p -= d * Intensity * dist;
        
        curUv = ToUv(p * Scale * minRes);
        
        accumulated += step * tex2D(Texture, curUv);
    }
    
    accumulated.xy = curUv;
    accumulated.z = RGBToHSL(tex2D(Texture, curUv).rgb).z;
    
    return accumulated;
}

BEGIN_TECHNIQUE(Technique1)
    BEGIN_PASS(InkPhasingSwirlShader)         
        PIXEL_SHADER(compile ps_3_0 InkPhasingSwirlFragment())         
    END_PASS
END_TECHNIQUE
