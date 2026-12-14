namespace Crimson.Graphics;

/// <summary>
/// Contains various extension methods and properties.
/// </summary>
public static class Extensions
{
    extension(PixelFormat format)
    {
        /// <summary>
        /// Gets the number of bytes per pixel.
        /// </summary>
        public uint BytesPerPixel
        {
            get => format switch
            {
                PixelFormat.RGBA8 => 4,
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
            };
        }

        /// <summary>
        /// Gets the number of bits per pixel.
        /// </summary>
        public uint BitsPerPixel => format.BytesPerPixel * 8;
    }
}