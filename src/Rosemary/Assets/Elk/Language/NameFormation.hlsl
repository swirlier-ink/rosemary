#include "../../common.h"

sampler NoiseTexture : register(s0);

float2 Source;
float Threshold;
float2 Offset;

TEXTURE_SIZE(TextureSize, 0)

float4 NameFormationShaderFragment(float2 uv : TEXCOORD0, float4 baseColor : COLOR0) : COLOR0
{
    uv.x *= Source.y / Source.x;
    
    uv += Offset;

    bool center = tex2D(NoiseTexture, uv).r >= Threshold;
    
    float2 pixel = 2 / TextureSize;
    
    float4 step = float4(pixel, -pixel.y, 0);
    
    bool upLeft = tex2D(NoiseTexture, uv - step.xy).r >= Threshold;
    bool left = tex2D(NoiseTexture, uv - step.xw).r >= Threshold;
    bool downLeft = tex2D(NoiseTexture, uv - step.xz).r >= Threshold;
    
    bool upRight = tex2D(NoiseTexture, uv + step.xz).r >= Threshold;
    bool right = tex2D(NoiseTexture, uv + step.xw).r >= Threshold;
    bool downRight = tex2D(NoiseTexture, uv + step.xy).r >= Threshold;
    
    bool up = tex2D(NoiseTexture, uv - step.wy).r >= Threshold;
    bool down = tex2D(NoiseTexture, uv + step.wy).r >= Threshold;
    
    return (center + upLeft + left + downLeft + upRight + right + downRight + up + down) / 9;
}

BEGIN_TECHNIQUE(Technique1)
    BEGIN_PASS(NameFormationShader)  
        PIXEL_SHADER(compile ps_3_0 NameFormationShaderFragment())   
    END_PASS
END_TECHNIQUE
