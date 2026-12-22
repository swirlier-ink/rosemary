#include "../common.h"
#include "../colors.h"

sampler2D Tiles : register(s0);

float2 Source;
float2 PlayerCenter;

float Zoom;

float4 InnerColor;
float4 OuterColor;

VIEWPORT_SIZE(ScreenSize)

float Map(float value, float start1, float stop1, float start2, float stop2)
{
    value = clamp(value, start1, stop1);
    return start2 + (stop2 - start2) * ((value - start1) / (stop1 - start1));
}

float4 InkPhasingTileFragment(float2 uv : TEXCOORD0, float2 svPos : SV_POSITION) : COLOR0
{
    float4 tile = tex2D(Tiles, uv);
    
    float2 pixel = 2 / Source;
    
    float4 step = float4(pixel, -pixel.y, 0);
    
    float dist = length((svPos / 2500) - (PlayerCenter / 2500)) * 2 * Zoom;
    
    float threshold = 0.04; // saturate((dist * 0.5f)) + 0.001;
    
    bool center = tile.a < threshold;
    
    bool left = tex2D(Tiles, uv - step.xw).a < threshold;
    bool right = tex2D(Tiles, uv + step.xw).a < threshold;
    
    bool up = tex2D(Tiles, uv - step.wy).a < threshold;
    bool down = tex2D(Tiles, uv + step.wy).a < threshold;
    
    float edge = !center * (left + right + up + down);
    
    float4 base = float4(OuterColor.xyz * 0.06, 1); // * !center;
    
    float interpolator = saturate(1 - pow(dist * 2, 1.3));
    
    float4 outline = OklabLerp(OuterColor, InnerColor, interpolator) * saturate(edge);
    outline *= Map(dist, 0.57, 0.6, 1, 0);
    
    return base + outline;
}

BEGIN_TECHNIQUE(Technique1)
    BEGIN_PASS(InkPhasingTileShader)        
        PIXEL_SHADER(compile ps_3_0 InkPhasingTileFragment())         
    END_PASS
END_TECHNIQUE
