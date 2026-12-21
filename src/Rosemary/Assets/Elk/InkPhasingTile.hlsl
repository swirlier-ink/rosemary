#include "../common.h"

sampler2D Tiles : register(s0);

float2 Source;
float2 PlayerCenter;

float4 InnerColor;
float4 OuterColor;

VIEWPORT_SIZE(ScreenSize)

float4 InkPhasingTileFragment(float2 uv : TEXCOORD0, float2 svPos : SV_POSITION) : COLOR0
{
    bool center = tex2D(Tiles, uv).a < 0.3;
    
    float2 pixel = 2 / Source;
    
    float4 step = float4(pixel, -pixel.y, 0);
    
    float dist = length((svPos / ScreenSize) - (PlayerCenter / ScreenSize)) * 2;
    
    bool left = tex2D(Tiles, uv - step.xw).a < 0.3;
    bool right = tex2D(Tiles, uv + step.xw).a < 0.3;
    
    bool up = tex2D(Tiles, uv - step.wy).a < 0.3;
    bool down = tex2D(Tiles, uv + step.wy).a < 0.3;
    
    float outline = !center * (left + right + up + down);
    
    return InnerColor * saturate(outline); //* (1 - dist);
}

BEGIN_TECHNIQUE(Technique1)
    BEGIN_PASS(InkPhasingTileShader)        
        PIXEL_SHADER(compile ps_3_0 InkPhasingTileFragment())         
    END_PASS
END_TECHNIQUE
