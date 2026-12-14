using System.Drawing;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Crimson.Core;
using Crimson.Graphics.Utils;
using Crimson.Math;
using piko.SDL3;
using piko.SDL3.ShaderCross;

namespace Crimson.Graphics;

/// <summary>
/// Contains core objects that cannot be shared between renderers.
/// </summary>
internal unsafe class RenderContext : IDisposable
{
    /// <summary>
    /// 32MiB initial transfer buffer size.
    /// </summary>
    private const uint InitialTransferBufferSize = 32 * 1024 * 1024;
    
    private SDL.GPUTransferBuffer _transferBuffer;
    private uint _transferBufferSize;
    private uint _transferBufferOffset;
    
    /// <summary>
    /// The window associated with this context.
    /// </summary>
    public readonly SDL.Window Window;

    /// <summary>
    /// The GPU device associated with this context.
    /// </summary>
    public readonly SDL.GPUDevice Device;

    /// <summary>
    /// The mipmap generation queue. Add textures here to generate mipmaps for them.
    /// </summary>
    public readonly HashSet<SDL.GPUTexture> MipmapQueue;
    
    public RenderContext(SDL.Window window)
    {
        Window = window;
        MipmapQueue = [];

        uint createProps = SDL.CreateProperties();
        // always enable Vulkan as all platforms should support it in some way
        SDL.SetBooleanProperty(createProps, SDL.Prop.GpuDeviceCreateShadersSpirvBoolean, true);
        
        // enable D3D12 on windows
        if (OperatingSystem.IsWindows())
            SDL.SetBooleanProperty(createProps, SDL.Prop.GpuDeviceCreateShadersDxilBoolean, true);
        
        // enable metal on macos
        if (OperatingSystem.IsMacOS())
            SDL.SetBooleanProperty(createProps, SDL.Prop.GpuDeviceCreateShadersMslBoolean, true);

        Logger.Trace("Creating device.");
        Device = SDL.CreateGPUDeviceWithProperties(createProps).Check("Create device");
        SDL.DestroyProperties(createProps);
        
        Logger.Trace("Associating window with device.");
        SDL.ClaimWindowForGPUDevice(Device, Window).Check("Claim window for device");

        uint deviceProps = SDL.GetGPUDeviceProperties(Device);
        Logger.Info($"Backend: {SDL.GetGPUDeviceDriver(Device)}");
        Logger.Info($"Device: {SDL.GetStringProperty(deviceProps, SDL.Prop.GpuDeviceNameString, "unknown")}");
        Logger.Info($"Driver: {SDL.GetStringProperty(deviceProps, SDL.Prop.GpuDeviceDriverInfoString, "unknown")}");
        SDL.DestroyProperties(deviceProps);

        _transferBuffer = CreateTransferBuffer(SDL.GPUTransferBufferUsage.Upload, InitialTransferBufferSize);
        _transferBufferSize = InitialTransferBufferSize;
        _transferBufferOffset = 0;
    }

    public SDL.GPUBuffer CreateBuffer(SDL.GPUBufferUsageFlags usage, uint size)
    {
        SDL.GPUBufferCreateInfo bufferInfo = new()
        {
            Usage = usage,
            Size = size
        };
        
        Logger.Trace($"Creating {size / 1024}KiB buffer.");
        return SDL.CreateGPUBuffer(Device, &bufferInfo).Check("Create buffer");
    }

    public SDL.GPUShader CreateShader(SDLShaderCross.ShaderStage stage, string name, string entryPoint)
    {
        Logger.Trace($"Creating shader \"{name}\"...");
        
        string basePath = Path.Combine(AppContext.BaseDirectory, "Shaders");
        string path = Path.Combine(basePath, $"{name}.hlsl");
        
        nint pEntryPoint = Marshal.StringToHGlobalAnsi(entryPoint);

        try
        {
            string hlsl = File.ReadAllText(path);
            nint pHlsl = Marshal.StringToHGlobalAnsi(hlsl);
            nint pIncludeDir = Marshal.StringToHGlobalAnsi(basePath);

            nuint spirvSize;
            nint spirv;

            try
            {
                SDLShaderCross.HLSLInfo hlslInfo = new()
                {
                    ShaderStage = stage,
                    Source = (sbyte*) pHlsl,
                    Entrypoint = (sbyte*) pEntryPoint,
                    IncludeDir = (sbyte*) pIncludeDir
                };

                Logger.Trace("  ... HLSL -> SPV");
                spirv = SDLShaderCross.CompileSPIRVFromHLSL(&hlslInfo, &spirvSize).Check("Compile HLSL");
            }
            finally
            {
                Marshal.FreeHGlobal(pIncludeDir);
                Marshal.FreeHGlobal(pHlsl);
            }

            SDLShaderCross.GraphicsShaderMetadata* metadata = null;
            
            try
            {
                metadata = SDLShaderCross.ReflectGraphicsSPIRV((byte*) spirv, spirvSize, 0);

                SDLShaderCross.SPIRVInfo spirvInfo = new()
                {
                    ShaderStage = stage,
                    Bytecode = (byte*) spirv,
                    BytecodeSize = spirvSize,
                    Entrypoint = (sbyte*) pEntryPoint
                };

                Logger.Trace("  ... SPV -> Shader");
                return SDLShaderCross.CompileGraphicsShaderFromSPIRV(Device, &spirvInfo, &metadata->ResourceInfo, 0)
                    .Check("Compile shader");
            }
            finally
            {
                NativeMemory.Free(metadata);
                NativeMemory.Free((void*) spirv);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pEntryPoint);
        }
    }

    public SDL.GPUTransferBuffer GetUploadBuffer(uint size, out uint offset, out bool shouldCycle)
    {
        // resize the buffer if needed
        if (size > _transferBufferSize)
        {
            Logger.Debug($"Requested upload size ({size / 1024}KiB) is larger than the transfer buffer ({_transferBufferSize / 1024}KiB)! It will be resized.");
            SDL.ReleaseGPUTransferBuffer(Device, _transferBuffer);
            // ensure the buffer can fit the data, then round it to the next power of 2 for some wiggle room.
            _transferBufferSize = BitOperations.RoundUpToPowerOf2(size);
            _transferBuffer = CreateTransferBuffer(SDL.GPUTransferBufferUsage.Upload, _transferBufferSize);
            _transferBufferOffset = 0;
        }

        shouldCycle = false;
        if (_transferBufferOffset + size >= _transferBufferSize)
        {
            shouldCycle = true;
            _transferBufferOffset = 0;
        }

        offset = _transferBufferOffset;
        _transferBufferOffset += size;

        return _transferBuffer;
    }

    /// <summary>
    /// Perform a single copy of some data to a texture.
    /// </summary>
    /// <param name="texture">The texture to copy to.</param>
    /// <param name="data">A pointer to the data to copy.</param>
    /// <param name="size">The size of the region to copy to.</param>
    /// <param name="format">The format to use when uploading.</param>
    /// <remarks>This is <b>NOT</b> meant to handle lots of copies to the same texture, as it performs a separate copy
    /// pass + command buffer submission each time. You should use a custom copy routine for multiple copies.</remarks>
    // todo Vec2<uint> position
    public void CopyDataToTexture(SDL.GPUTexture texture, void* data, Size<uint> size, PixelFormat format)
    {
        uint dataSize = size.Width * size.Height * format.BytesPerPixel;

        Logger.Trace($"Uploading {dataSize / 1024}KiB of data to texture {texture.Handle}.");
        
        SDL.GPUTransferBuffer transBuffer = GetUploadBuffer(dataSize, out uint offset, out bool cycle);
        nint pMapped = SDL.MapGPUTransferBuffer(Device, transBuffer, cycle).Check("Map transfer buffer");
        Unsafe.CopyBlock((byte*) pMapped + offset, data, dataSize);
        SDL.UnmapGPUTransferBuffer(Device, transBuffer);

        SDL.GPUCommandBuffer cb = SDL.AcquireGPUCommandBuffer(Device).Check("Acquire command buffer");
        SDL.GPUCopyPass pass = SDL.BeginGPUCopyPass(cb).Check("Begin copy pass");

        SDL.GPUTextureTransferInfo src = new()
        {
            TransferBuffer = transBuffer,
            Offset = offset,
            PixelsPerRow = size.Width,
            RowsPerLayer = size.Height
        };

        SDL.GPUTextureRegion dest = new()
        {
            Texture = texture,
            X = 0,
            Y = 0,
            Z = 0,
            W = size.Width,
            H = size.Height,
            D = 1,
            Layer = 0,
            MipLevel = 0
        };
        
        SDL.UploadToGPUTexture(pass, &src, &dest, false);
        
        SDL.EndGPUCopyPass(pass);
        SDL.SubmitGPUCommandBuffer(cb).Check("Submit command buffer");
    }
    
    public void Dispose()
    {
        Logger.Trace("Releasing transfer buffer.");
        SDL.ReleaseGPUTransferBuffer(Device, _transferBuffer);
        
        Logger.Trace("Releasing window from device.");
        SDL.ReleaseWindowFromGPUDevice(Device, Window);
        
        Logger.Trace("Destroying device.");
        SDL.DestroyGPUDevice(Device);
    }

    private SDL.GPUTransferBuffer CreateTransferBuffer(SDL.GPUTransferBufferUsage usage, uint size)
    {
        SDL.GPUTransferBufferCreateInfo bufferInfo = new()
        {
            Usage = usage,
            Size = size
        };
        
        Logger.Trace($"Creating {size / 1024}KiB transfer buffer.");
        return SDL.CreateGPUTransferBuffer(Device, &bufferInfo).Check("Create transfer buffer");
    }
}