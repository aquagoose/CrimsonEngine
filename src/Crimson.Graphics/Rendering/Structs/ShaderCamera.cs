using System.Numerics;
using System.Runtime.InteropServices;

namespace Crimson.Graphics.Rendering.Structs;

/// <summary>
/// Represents the camera data that is sent to a shader.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly struct ShaderCamera
{
    public readonly Matrix4x4 Projection;

    public readonly Matrix4x4 View;

    public ShaderCamera(Matrix4x4 projection, Matrix4x4 view)
    {
        Projection = projection;
        View = view;
    }
}