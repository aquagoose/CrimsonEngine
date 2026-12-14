using Crimson.Core;
using Crimson.Graphics.Utils;
using Crimson.Math;
using piko.SDL3;

namespace Crimson.Graphics;

/// <summary>
/// A GPU-stored image, that can be applied to <see cref="Material"/>s, <see cref="Sprite"/>s,
/// and drawn by the <see cref="Renderer"/>.
/// </summary>
public class Texture : IDisposable
{
    public bool IsDisposed { get; private set; }
    
    private readonly RenderContext _context;

    internal readonly SDL.GPUTexture Handle;

    public readonly Size<uint> Size;

    public readonly PixelFormat Format;
    
    public unsafe Texture(byte[]? data, Size<uint> size, PixelFormat format, bool generateMips = true)
    {
        _context = Renderer.Context;
        Size = size;
        Format = format;

        SDL.GPUTextureCreateInfo textureInfo = new()
        {
            Type = SDL.GPUTextureType.Type2d,
            Width = Size.Width,
            Height = Size.Height,
            LayerCountOrDepth = 1,
            Format = format.ToSDL(),
            NumLevels = 1,
            Usage = SDL.GPUTextureUsageFlags.Sampler,
            SampleCount = SDL.GPUSampleCount.Count1
        };
        
        Logger.Trace($"Creating {size} texture.");
        Handle = SDL.CreateGPUTexture(_context.Device, &textureInfo).Check("Create texture");

        if (data is null)
            return;
        
        fixed (byte* pData = data)
            _context.CopyDataToTexture(Handle, pData, Size, Format);
    }

    public Texture(Bitmap bitmap, bool generateMips = true) : this(bitmap.Data, bitmap.Size, bitmap.Format, generateMips) { }

    public Texture(string path, bool generateMips = true) : this(new Bitmap(path), generateMips) { }

    /// <summary>
    /// Disposes of this <see cref="Texture"/>.
    /// </summary>
    public void Dispose()
    {
        if (IsDisposed)
            return;
        IsDisposed = true;
        
        Logger.Trace($"Releasing texture {Handle.Handle}.");
        SDL.ReleaseGPUTexture(_context.Device, Handle);
    }
}