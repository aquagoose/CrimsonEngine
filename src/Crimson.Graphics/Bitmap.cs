using Crimson.Math;
using StbImageSharp;

namespace Crimson.Graphics;

/// <summary>
/// Stores and loads 2D image data.
/// </summary>
public struct Bitmap
{
    /// <summary>
    /// The image data, in the format denoted by <see cref="Format"/>.
    /// </summary>
    public byte[] Data;

    /// <summary>
    /// The size in pixels.
    /// </summary>
    public Size<uint> Size;

    /// <summary>
    /// The pixel format of the image <see cref="Data"/>.
    /// </summary>
    public PixelFormat Format;

    /// <summary>
    /// Constructs a <see cref="Bitmap"/>.
    /// </summary>
    /// <param name="data">The image data, in the format denoted by <paramref name="format"/>.</param>
    /// <param name="size">The size in pixels.</param>
    /// <param name="format">The pixel format of the image <paramref name="data"/>.</param>
    public Bitmap(byte[] data, Size<uint> size, PixelFormat format)
    {
        Data = data;
        Size = size;
        Format = format;
    }

    /// <summary>
    /// Load a <see cref="Bitmap"/> from the given path.
    /// </summary>
    /// <param name="path">The path to the image file.</param>
    /// <remarks>
    /// Supported formats:
    /// <list type="bullet">
    ///     <item>PNG</item>
    ///     <item>JPEG</item>
    ///     <item>TGA</item>
    ///     <item>BMP</item>
    ///     <item>PSD</item>
    /// </list>
    /// Generally, PNG and JPEG should be used when possible.
    /// </remarks>
    public Bitmap(string path)
    {
        using FileStream stream = File.OpenRead(path);
        // todo support Red/RedGreen?
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        Data = image.Data;
        Size = new Size<uint>((uint) image.Width, (uint) image.Height);
        Format = PixelFormat.RGBA8; // loading with RedGreenBlueAlpha will always load RGBA8.
    }
}