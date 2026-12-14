#include "CGECore.hlsli"

struct VSInput
{
    float2 Position : TEXCOORD0;
    float2 TexCoord : TEXCOORD1;
    float4 Tint     : TEXCOORD2;
};

struct VSOutput
{
    float4 Position : SV_Position;
    float2 TexCoord : TEXCOORD0;
    float4 Tint     : COLOR0;
};

struct SpriteCamera
{
    float4x4 Projection;
    float4x4 Transform;
};

VTX_UNIFORM(SpriteCamera, Camera, 0)
PXL_SAMPLER2D(Sprite, 0)

VSOutput VSMain(const in VSInput input)
{
    VSOutput output;
    
    output.Position = mul(Camera.Projection, mul(Camera.Transform, float4(input.Position, 0.0, 1.0)));
    output.TexCoord = input.TexCoord;
    output.Tint = input.Tint;
    
    return output;
}

float4 PSMain(const in VSOutput input) : SV_Target0
{
    return SAMPLE(Sprite, input.TexCoord) * input.Tint;
}