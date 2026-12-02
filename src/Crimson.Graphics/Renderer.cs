using System.Diagnostics;
using piko.SDL3;

namespace Crimson.Graphics;

/// <summary>
/// Responsible for drawing all the (un)fancy graphics to the screen.
/// </summary>
public static class Renderer
{
    private static bool _isInitialized;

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

        _isInitialized = true;
    }

    /// <summary>
    /// Frees the <see cref="Renderer"/>.
    /// </summary>
    public static void Free()
    {
        CheckInitialized();

        _isInitialized = false;
    }

    [Conditional("DEBUG")]
    private static void CheckInitialized()
    {
        Debug.Assert(_isInitialized, "The renderer has not been initialized!");
    }
}