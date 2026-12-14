using System.Numerics;
using Crimson.Core;
using Crimson.Graphics.Utils;
using piko.SDL3;
using piko.SDL3.ShaderCross;
using Index = uint;

namespace Crimson.Graphics.Rendering;

internal sealed unsafe class TextureBatcher : IDisposable
{
    /// <summary>
    /// The initial maximum size of the batcher, before resizing.
    /// </summary>
    private const uint InitialMaxBatchSize = 4096;

    private const uint NumVertices = 4;
    private const uint NumIndices = 6;
    
    private readonly RenderContext _context;

    private SDL.GPUBuffer _vertexBuffer;
    private SDL.GPUBuffer _indexBuffer;

    private readonly SDL.GPUGraphicsPipeline _pipeline;
    
    public TextureBatcher(RenderContext context, SDL.GPUTextureFormat targetFormat)
    {
        _context = context;
        
        _vertexBuffer = _context.CreateBuffer(SDL.GPUBufferUsageFlags.Vertex, InitialMaxBatchSize * NumVertices * (uint) sizeof(Vertex));
        _indexBuffer = _context.CreateBuffer(SDL.GPUBufferUsageFlags.Index, InitialMaxBatchSize * NumIndices * sizeof(Index));

        SDL.GPUShader vShader = _context.CreateShader(SDLShaderCross.ShaderStage.Vertex, "TextureBatcher", "VSMain");
        SDL.GPUShader pShader = _context.CreateShader(SDLShaderCross.ShaderStage.Fragment, "TextureBatcher", "PSMain");

        SDL.GPUColorTargetDescription targetDesc = new()
        {
            Format = targetFormat,
            BlendState = SDLUtils.NonPremultipliedBlend
        };
        
        SDL.GPUVertexBufferDescription vertexBufferDesc = new()
        {
            Slot = 0,
            Pitch = (uint) sizeof(Vertex),
            InputRate = SDL.GPUVertexInputRate.Vertex,
            InstanceStepRate = 0
        };

        SDL.GPUVertexAttribute* inputLayout = stackalloc SDL.GPUVertexAttribute[3]
        {
            new SDL.GPUVertexAttribute
            {
                Location = 0,
                Format = SDL.GPUVertexElementFormat.Float2,
                Offset = 0,
                BufferSlot = 0
            },
            new SDL.GPUVertexAttribute
            {
                Location = 1,
                Format = SDL.GPUVertexElementFormat.Float2,
                Offset = 8,
                BufferSlot = 0
            },
            new SDL.GPUVertexAttribute
            {
                Location = 2,
                Format = SDL.GPUVertexElementFormat.Float4,
                Offset = 16,
                BufferSlot = 0
            }
        };

        SDL.GPUGraphicsPipelineCreateInfo pipelineInfo = new()
        {
            VertexShader = vShader,
            FragmentShader = pShader,
            PrimitiveType = SDL.GPUPrimitiveType.Trianglelist,
            TargetInfo = new SDL.GPUGraphicsPipelineTargetInfo
            {
                NumColorTargets = 1,
                ColorTargetDescriptions = &targetDesc,
                HasDepthStencilTarget = false
            },
            VertexInputState = new SDL.GPUVertexInputState
            {
                NumVertexBuffers = 1,
                VertexBufferDescriptions = &vertexBufferDesc,
                NumVertexAttributes = 3,
                VertexAttributes = inputLayout
            },
            RasterizerState = new SDL.GPURasterizerState
            {
                CullMode = SDL.GPUCullMode.Back,
                FrontFace = SDL.GPUFrontFace.Clockwise,
                FillMode = SDL.GPUFillMode.Fill
            },
            DepthStencilState = new SDL.GPUDepthStencilState
            {
                EnableDepthTest = false,
                EnableDepthWrite = false
            },
            MultisampleState = new SDL.GPUMultisampleState
            {
                SampleCount = SDL.GPUSampleCount.Count1
            }
        };

        Logger.Trace("Creating batcher pipeline.");
        _pipeline = SDL.CreateGPUGraphicsPipeline(_context.Device, &pipelineInfo).Check("Create pipeline");
        
        SDL.ReleaseGPUShader(_context.Device, pShader);
        SDL.ReleaseGPUShader(_context.Device, vShader);
    }
    
    public void Dispose()
    {
        SDL.ReleaseGPUGraphicsPipeline(_context.Device, _pipeline);
        SDL.ReleaseGPUBuffer(_context.Device, _indexBuffer);
        SDL.ReleaseGPUBuffer(_context.Device, _vertexBuffer);
    }

    private readonly struct Vertex
    {
        public readonly Vector2 Position;
        public readonly Vector2 TexCoord;
        public readonly Vector4 Tint; // todo color struct

        public Vertex(Vector2 position, Vector2 texCoord, Vector4 tint)
        {
            Position = position;
            TexCoord = texCoord;
            Tint = tint;
        }
    }
}