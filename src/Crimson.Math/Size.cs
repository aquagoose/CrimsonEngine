using System.Numerics;

namespace Crimson.Math;

/// <summary>
/// A 2-dimensional Size with a width and height.
/// </summary>
/// <typeparam name="T">Any numeric type.</typeparam>
public struct Size<T> : IEquatable<Size<T>> where T : INumber<T>
{
    /// <summary>
    /// The width.
    /// </summary>
    public T Width;

    /// <summary>
    /// The height.
    /// </summary>
    public T Height;

    /// <summary>
    /// Constructs a <see cref="Size{T}"/> from a width and height.
    /// </summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public Size(T width, T height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Constructs a <see cref="Size{T}"/> from a scalar value.
    /// </summary>
    /// <param name="wh">The value to apply to both the width and height.</param>
    public Size(T wh)
    {
        Width = wh;
        Height = wh;
    }


    public bool Equals(Size<T> other)
    {
        return EqualityComparer<T>.Default.Equals(Width, other.Width) &&
               EqualityComparer<T>.Default.Equals(Height, other.Height);
    }

    public override bool Equals(object? obj)
    {
        return obj is Size<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Width, Height);
    }

    public static bool operator ==(Size<T> left, Size<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Size<T> left, Size<T> right)
    {
        return !left.Equals(right);
    }

    public override string ToString()
    {
        return $"{Width}x{Height}";
    }
}