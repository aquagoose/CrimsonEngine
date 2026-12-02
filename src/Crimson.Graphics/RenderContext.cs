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
        
        Logger.Trace("Associating window with device.");
        SDL.ClaimWindowForGPUDevice(Device, Window).Check("Claim window for device");
    }
    
    public void Dispose()
    {
        SDL.ReleaseWindowFromGPUDevice(Device, Window);
        SDL.DestroyGPUDevice(Device);
    }
}