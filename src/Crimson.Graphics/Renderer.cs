using System.Diagnostics;
using System.Numerics;
using Crimson.Core;
using Crimson.Graphics.Rendering;
using Crimson.Graphics.Utils;
using piko.SDL3;

namespace Crimson.Graphics;

/// <summary>
/// Responsible for drawing all the (un)fancy graphics to the screen.
/// </summary>
public static class Renderer
{
    private static bool _isInitialized;

    private static TextureBatcher _uiBatcher = null;

    /// <summary>
    /// The <see cref="RenderContext"/> for this renderer.
    /// </summary>
    internal static RenderContext Context = null!;

    /// <summary>
    /// Gets if the <see cref="Renderer"/> has been initialized.
    /// </summary>
    public static bool IsInitialized => _isInitialized;

    /// <summary>
    /// Initializes the <see cref="Renderer"/>.
    /// <param name="window">The SDL3 window to associate with this renderer.</param>
    /// </summary>
    public static void Init(SDL.Window window)
    {
        Debug.Assert(!_isInitialized, "The renderer has already been initialized!");
        
        Context = new RenderContext(window);

        Logger.Debug("Creating UI batcher.");
        _uiBatcher = new TextureBatcher(Context, SDL.GetGPUSwapchainTextureFormat(Context.Device, Context.Window));
        
        _isInitialized = true;
    }

    /// <summary>
    /// Frees the <see cref="Renderer"/>.
    /// </summary>
    public static void Free()
    {
        CheckInitialized();

        SDL.WaitForGPUIdle(Context.Device).Check("Wait for device idle");
        
        _uiBatcher.Dispose();
        Context.Dispose();
        
        _isInitialized = false;
    }

    public static void NewFrame()
    {
        _uiBatcher.ClearDrawQueue();
    }

    public static void DrawImage(Texture texture, Vector2 position, Color? tint = null)
    {
        Vector2 topLeft = position;
        Vector2 topRight = position + new Vector2(texture.Size.Width, 0);
        Vector2 bottomLeft = position + new Vector2(0, texture.Size.Height);
        Vector2 bottomRight = position + new Vector2(texture.Size.Width, texture.Size.Height);

        TextureBatcher.Draw draw =
            new TextureBatcher.Draw(texture, topLeft, topRight, bottomLeft, bottomRight, tint ?? Color.White);
        _uiBatcher.AddDrawToQueue(in draw);
    }

    /// <summary>
    /// Render everything and draw it to the window.
    /// </summary>
    public static unsafe void Render()
    {
        CheckInitialized();
        SDL.GPUCommandBuffer cb = SDL.AcquireGPUCommandBuffer(Context.Device).Check("Acquire command buffer");

        SDL.WaitAndAcquireGPUSwapchainTexture(cb, Context.Window, out SDL.GPUTexture swapchainTexture, out _, out _)
            .Check("Acquire swapchain texture");

        // don't try to render if there is no swapchain texture
        if (swapchainTexture.IsNull)
        {
            SDL.CancelGPUCommandBuffer(cb).Check("Cancel command buffer");
            return;
        }

        foreach (SDL.GPUTexture texture in Context.MipmapQueue)
        {
            Logger.Trace($"Generating mipmaps for texture {texture.Handle}.");
            SDL.GenerateMipmapsForGPUTexture(cb, texture);
        }
        Context.MipmapQueue.Clear();

        SDL.GPUColorTargetInfo targetInfo = new()
        {
            Texture = swapchainTexture,
            ClearColor = new SDL.FColor(1.0f, 0.5f, 0.25f, 1.0f),
            LoadOp = SDL.GPULoadOp.Clear,
            StoreOp = SDL.GPUStoreOp.Store
        };
        
        _uiBatcher.Render(cb, swapchainTexture);
        
        SDL.SubmitGPUCommandBuffer(cb).Check("Submit command buffer");
    }

    [Conditional("DEBUG")]
    private static void CheckInitialized()
    {
        Debug.Assert(_isInitialized, "The renderer has not been initialized!");
    }
}