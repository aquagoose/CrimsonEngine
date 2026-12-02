using System.Diagnostics;
using Crimson.Graphics.Utils;
using piko.SDL3;

namespace Crimson.Graphics;

/// <summary>
/// Responsible for drawing all the (un)fancy graphics to the screen.
/// </summary>
public static class Renderer
{
    private static bool _isInitialized;

    /// <summary>
    /// The <see cref="RenderContext"/> for this renderer.
    /// </summary>
    internal static RenderContext Context;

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
        _isInitialized = true;
    }

    /// <summary>
    /// Frees the <see cref="Renderer"/>.
    /// </summary>
    public static void Free()
    {
        CheckInitialized();

        SDL.WaitForGPUIdle(Context.Device).Check("Wait for device idle");
        
        // todo fancy dispose logic goes in here.......,,,,,
        
        Context.Dispose();
        _isInitialized = false;
    }

    [Conditional("DEBUG")]
    private static void CheckInitialized()
    {
        Debug.Assert(_isInitialized, "The renderer has not been initialized!");
    }
}