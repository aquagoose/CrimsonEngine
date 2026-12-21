using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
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
    private readonly List<Draw> _drawQueue;
    private readonly List<Batch> _batches;

    private SDL.GPUBuffer _vertexBuffer;
    private SDL.GPUBuffer _indexBuffer;
    private uint _maxDraws;

    private readonly SDL.GPUGraphicsPipeline _pipeline;

    private readonly SDL.GPUSampler _tempSampler;
    
    public TextureBatcher(RenderContext context, SDL.GPUTextureFormat targetFormat)
    {
        _context = context;
        _maxDraws = InitialMaxBatchSize;
        _drawQueue = [];
        _batches = [];
        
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

        SDL.GPUSamplerCreateInfo samplerInfo = new()
        {
            MinFilter = SDL.GPUFilter.Linear,
            MagFilter = SDL.GPUFilter.Linear,
            MipmapMode = SDL.GPUSamplerMipmapMode.Linear,
            AddressModeU = SDL.GPUSamplerAddressMode.Repeat,
            AddressModeV = SDL.GPUSamplerAddressMode.Repeat,
            MinLod = 0,
            MaxLod = float.MaxValue
        };
        
        Logger.Trace("Creating temporary sampler.");
        _tempSampler = SDL.CreateGPUSampler(_context.Device, &samplerInfo).Check("Create sampler");
    }

    public void ClearDrawQueue()
    {
        _drawQueue.Clear();
    }
    
    public void AddDrawToQueue(ref readonly Draw draw)
    {
        _drawQueue.Add(draw);
    }

    public void Render(SDL.GPUCommandBuffer cb, SDL.GPUTexture colorTexture)
    {
        uint numTotalDraws = (uint) _drawQueue.Count;
        // don't even bother
        if (numTotalDraws == 0)
            return;
        
        uint numVertices = numTotalDraws * NumVertices;
        uint numIndices = numTotalDraws * NumIndices;

        // resize the vtx + idx buffers if necessary
        if (numTotalDraws > _maxDraws)
        {
            Logger.Debug($"Number of draws ({numTotalDraws}) is larger than the maximum batch size ({_maxDraws})! Resizing buffers.");
            _maxDraws = BitOperations.RoundUpToPowerOf2(numTotalDraws);
            SDL.ReleaseGPUBuffer(_context.Device, _vertexBuffer);
            SDL.ReleaseGPUBuffer(_context.Device, _indexBuffer);
            _vertexBuffer = _context.CreateBuffer(SDL.GPUBufferUsageFlags.Vertex, (uint) (_maxDraws * NumVertices * sizeof(Vertex)));
            _indexBuffer = _context.CreateBuffer(SDL.GPUBufferUsageFlags.Index, (uint) (_maxDraws * NumIndices * sizeof(Index)));
        }

        SDL.GPUTransferBuffer transBuffer = _context.GetUploadBuffer(
            (uint) (numVertices * sizeof(Vertex) + numIndices * sizeof(uint)), out uint offset, out bool cycle);

        // data copy to transfer buffer
        {
            nint mapped = SDL.MapGPUTransferBuffer(_context.Device, transBuffer, cycle).Check("Map transfer buffer");
            Vertex* vertices = (Vertex*) (mapped + offset);
            Index* indices = (Index*) (mapped + offset + numVertices * sizeof(Vertex));

            ReadOnlySpan<Draw> draws = CollectionsMarshal.AsSpan(_drawQueue);
            _batches.Clear();
            Texture? currentTexture = null;
            uint drawOffset = 0;
            uint numDraws = 0; // number of draws in this batch
            for (uint i = 0; i < draws.Length; i++)
            {
                ref readonly Draw draw = ref draws[(int) i];
                if (draw.Texture != currentTexture && currentTexture != null)
                {
                    Debug.Assert(numDraws > 0);
                    _batches.Add(new Batch(currentTexture, drawOffset, numDraws));
                    drawOffset = numDraws;
                    numDraws = 0;
                }

                currentTexture = draw.Texture;

                uint vOffset = i * NumVertices;
                uint iOffset = i * NumIndices;

                vertices[vOffset + 0] = new Vertex(draw.TopLeft, new Vector2(0, 0), draw.Tint);
                vertices[vOffset + 1] = new Vertex(draw.TopRight, new Vector2(1, 0), draw.Tint);
                vertices[vOffset + 2] = new Vertex(draw.BottomRight, new Vector2(1, 1), draw.Tint);
                vertices[vOffset + 3] = new Vertex(draw.BottomLeft, new Vector2(0, 1), draw.Tint);

                indices[iOffset + 0] = 0 + vOffset;
                indices[iOffset + 1] = 1 + vOffset;
                indices[iOffset + 2] = 3 + vOffset;
                indices[iOffset + 3] = 1 + vOffset;
                indices[iOffset + 4] = 2 + vOffset;
                indices[iOffset + 5] = 3 + vOffset;

                numDraws++;
            }

            Debug.Assert(currentTexture != null);
            Debug.Assert(numDraws > 0);
            _batches.Add(new Batch(currentTexture, drawOffset, numDraws));

            SDL.UnmapGPUTransferBuffer(_context.Device, transBuffer);
        }

        // copy pass
        {
            SDL.GPUCopyPass pass = SDL.BeginGPUCopyPass(cb).Check("Begin copy pass");

            SDL.GPUTransferBufferLocation vtxSrc = new()
            {
                TransferBuffer = transBuffer,
                Offset = offset
            };

            SDL.GPUBufferRegion vtxDest = new()
            {
                Buffer = _vertexBuffer,
                Size = (uint) (numVertices * sizeof(Vertex)),
                Offset = 0,
            };
            
            SDL.UploadToGPUBuffer(pass, &vtxSrc, &vtxDest, false);

            SDL.GPUTransferBufferLocation idxSrc = new()
            {
                TransferBuffer = transBuffer,
                Offset = (uint) (offset + numVertices * sizeof(Vertex))
            };

            SDL.GPUBufferRegion idxDest = new()
            {
                Buffer = _indexBuffer,
                Size = (uint) (numIndices * sizeof(Index)),
                Offset = 0
            };
            
            SDL.UploadToGPUBuffer(pass, &idxSrc, &idxDest, false);
            
            SDL.EndGPUCopyPass(pass);
        }

        Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, 1280, 720, 0, -1, 1);
        Matrix4x4 transform = Matrix4x4.Identity;
        SpriteCamera camera = new SpriteCamera(projection, transform);
        SDL.PushGPUVertexUniformData(cb, 0, (nint) (&camera), 128);
        
        // draw pass
        {
            SDL.GPUColorTargetInfo targetInfo = new()
            {
                Texture = colorTexture,
                ClearColor = new SDL.FColor(0.0f, 0.0f, 0.0f, 1.0f),
                LoadOp = SDL.GPULoadOp.Clear, // todo shouldClear parameter
                StoreOp = SDL.GPUStoreOp.Store
            };

            SDL.GPURenderPass pass = SDL.BeginGPURenderPass(cb, &targetInfo, 1, null).Check("Begin render pass");
            SDL.BindGPUGraphicsPipeline(pass, _pipeline);
            SDL.BindGPUVertexBuffer(pass, 0, _vertexBuffer);
            SDL.BindGPUIndexBuffer(pass, _indexBuffer, SDL.GPUIndexElementSize.Size32bit);
            
            ReadOnlySpan<Batch> batches = CollectionsMarshal.AsSpan(_batches);
            for (int i = 0; i < batches.Length; i++)
            {
                ref readonly Batch batch = ref batches[i];

                SDL.GPUTextureSamplerBinding binding = new()
                {
                    Texture = batch.Texture.Handle,
                    Sampler = _tempSampler
                };
                SDL.BindGPUFragmentSamplers(pass, 0, &binding, 1);

                SDL.DrawGPUIndexedPrimitives(pass, batch.NumDraws * NumIndices, 1, batch.Offset * NumIndices, 0, 0);
            }
            
            SDL.EndGPURenderPass(pass);
        }
    }
    
    public void Dispose()
    {
        SDL.ReleaseGPUSampler(_context.Device, _tempSampler);
        SDL.ReleaseGPUGraphicsPipeline(_context.Device, _pipeline);
        SDL.ReleaseGPUBuffer(_context.Device, _indexBuffer);
        SDL.ReleaseGPUBuffer(_context.Device, _vertexBuffer);
    }

    public readonly struct Draw
    {
        public readonly Texture Texture;
        public readonly Vector2 TopLeft;
        public readonly Vector2 TopRight;
        public readonly Vector2 BottomLeft;
        public readonly Vector2 BottomRight;
        public readonly Color Tint;

        public Draw(Texture texture, Vector2 topLeft, Vector2 topRight, Vector2 bottomLeft, Vector2 bottomRight, Color tint)
        {
            Texture = texture;
            TopLeft = topLeft;
            TopRight = topRight;
            BottomLeft = bottomLeft;
            BottomRight = bottomRight;
            Tint = tint;
        }
    }

    private readonly struct Vertex
    {
        public readonly Vector2 Position;
        public readonly Vector2 TexCoord;
        public readonly Color Tint; // todo color struct

        public Vertex(Vector2 position, Vector2 texCoord, Color tint)
        {
            Position = position;
            TexCoord = texCoord;
            Tint = tint;
        }
    }

    private readonly struct Batch
    {
        public readonly Texture Texture;
        public readonly uint Offset;
        public readonly uint NumDraws;

        public Batch(Texture texture, uint offset, uint numDraws)
        {
            Texture = texture;
            Offset = offset;
            NumDraws = numDraws;
        }
    }

    private readonly struct SpriteCamera
    {
        public readonly Matrix4x4 Projection;
        public readonly Matrix4x4 Transform;

        public SpriteCamera(Matrix4x4 projection, Matrix4x4 transform)
        {
            Projection = projection;
            Transform = transform;
        }
    }
}