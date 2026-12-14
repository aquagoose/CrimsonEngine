using System.Runtime.CompilerServices;
using piko.Core;
using piko.SDL3;

namespace Crimson.Graphics.Utils;

internal static class SDLUtils
{
    public static SDL.GPUColorTargetBlendState NonPremultipliedBlend => new SDL.GPUColorTargetBlendState
    {
        EnableBlend = true,
        SrcColorBlendfactor = SDL.GPUBlendFactor.SrcAlpha,
        DstColorBlendfactor = SDL.GPUBlendFactor.OneMinusDstAlpha,
        ColorBlendOp = SDL.GPUBlendOp.Add,
        SrcAlphaBlendfactor = SDL.GPUBlendFactor.SrcAlpha,
        DstAlphaBlendfactor = SDL.GPUBlendFactor.OneMinusDstAlpha,
        AlphaBlendOp = SDL.GPUBlendOp.Add
    };
    
    public static uint CalculateMipLevels(uint width, uint height)
    {
        return (uint) (double.Floor(double.Log2(double.Max(width, height)))) + 1;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T Check<T>(this T handle, string operation) where T : IHandle
    {
        if (handle.IsNull)
            throw new Exception($"SDL operation \"{operation}\" failed: {SDL.GetError()}");
        return handle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Check(this bool b, string operation)
    {
        if (!b)
            throw new Exception($"SDL operation \"{operation}\" failed: {SDL.GetError()}");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nint Check(this nint p, string operation)
    {
        if (p == 0)
            throw new Exception($"SDL operation \"{operation}\" failed: {SDL.GetError()}");
        return p;
    }

    public static SDL.GPUTextureFormat ToSDL(this PixelFormat format)
    {
        return format switch
        {
            PixelFormat.RGBA8 => SDL.GPUTextureFormat.R8g8b8a8Unorm,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };
    }
}