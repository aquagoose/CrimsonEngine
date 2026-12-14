#ifndef CGECORE_H
#define CGECORE_H

#define UNIFORM(type, name, binding, set) cbuffer name##Buffer : register(b##binding, space##set) { type name; }
#define SAMPLER(type, name, binding, set) Texture##type name : register(t##binding, space##set);\
    SamplerState name##Sampler : register(s##binding, space##set);

#define VTX_UNIFORM(type, name, index) UNIFORM(type, name, index, 1)
#define VTX_SAMPLER2D(name, binding) SAMPLER(2D, name, binding, 0)

#define PXL_UNIFORM(name, type, index) UNIFORM(type, name, index, 3)
#define PXL_SAMPLER2D(name, binding) SAMPLER(2D, name, binding, 2)

#define SAMPLE(texture, texcoord) texture.Sample(texture##Sampler, texcoord)

#endif