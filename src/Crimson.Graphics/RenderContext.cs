using System.Numerics;
using Crimson.Core;
using Crimson.Graphics.Utils;
using Crimson.Math;
using piko.SDL3;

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
    
    public RenderContext(SDL.Window window)
    {
        Window = window;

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