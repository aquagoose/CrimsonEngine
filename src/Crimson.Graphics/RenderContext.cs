using Crimson.Core;
using Crimson.Graphics.Utils;
using piko.SDL3;

namespace Crimson.Graphics;

/// <summary>
/// Contains core objects that cannot be shared between renderers.
/// </summary>
internal class RenderContext : IDisposable
{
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
    }
    
    public void Dispose()
    {
        SDL.ReleaseWindowFromGPUDevice(Device, Window);
        SDL.DestroyGPUDevice(Device);
    }
}