// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>Draws indexed triangle meshes into a BGRA image with depth-tested opaque and additive materials.</summary>
internal sealed class FrameRenderer
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The largest 8-bit channel value.</summary>
    private const float ByteMaximum = 255;

    /// <summary>The offset added before truncating so that quantization rounds to nearest.</summary>
    private const float RoundingOffset = 0.5F;

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The alpha of a drawn pixel.</summary>
    private const byte Opaque = 255;

    /// <summary>The number of indices per triangle.</summary>
    private const int TriangleIndices = 3;

    /// <summary>The offset of a triangle's second index.</summary>
    private const int SecondIndex = 1;

    /// <summary>The offset of a triangle's third index.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The coverage at and above which a sampled pixel counts as opaque.</summary>
    private const float OpaqueCoverage = 0.999F;

    /// <summary>The viewport being drawn.</summary>
    private readonly ViewportState _viewport;

    /// <summary>The depth buffer.</summary>
    private readonly float[] _depth;

    /// <summary>The image the frame draws into.</summary>
    private readonly byte[] _pixels;

    /// <summary>The image width in pixels.</summary>
    private readonly int _width;

    /// <summary>The image height in pixels.</summary>
    private readonly int _height;

    /// <summary>The material facing the viewer for the triangle being filled.</summary>
    private MaterialValues[] _material = [];

    /// <summary>The image the material of the triangle being filled samples, or null.</summary>
    private TextureImage? _texture;

    /// <summary>Whether the triangle being filled is treated as a front face.</summary>
    private bool _front;

    /// <summary>Whether the mesh being drawn shades each face flat.</summary>
    private bool _flatShaded;

    /// <summary>Whether the triangle uses a material without an opaque diffuse layer.</summary>
    private bool _additive;

    /// <summary>Initializes a new instance of the <see cref="FrameRenderer"/> class.</summary>
    /// <param name="viewport">The viewport to draw.</param>
    /// <param name="targets">The targets that hold the depth buffer.</param>
    /// <param name="slot">The slot that receives the image.</param>
    internal FrameRenderer(ViewportState viewport, RenderTargets targets, FrameSlot slot)
    {
        _viewport = viewport;
        _depth = targets.Depth;
        _pixels = slot.Pixels;
        _width = targets.Width;
        _height = targets.Height;
    }

    /// <summary>Fills the image with the clear colour and resets the depth buffer.</summary>
    internal void Clear()
    {
        var clear = _viewport.Clear;
        var alpha = clear.Alpha;
        Span<byte> pixel =
        [
            Quantize((float)ViewportMath.SrgbEncode(clear.Blue) * alpha),
            Quantize((float)ViewportMath.SrgbEncode(clear.Green) * alpha),
            Quantize((float)ViewportMath.SrgbEncode(clear.Red) * alpha),
            Quantize(alpha),
        ];
        for (var offset = 0; offset < _pixels.Length; offset += BytesPerPixel)
        {
            pixel.CopyTo(_pixels.AsSpan(offset, BytesPerPixel));
        }

        Array.Fill(_depth, 1F);
    }

    /// <summary>Draws one mesh instance.</summary>
    /// <param name="draw">The instance and its resources.</param>
    internal void Draw(in DrawItem draw)
    {
        var vertices = VertexStage.Transform(draw, _viewport.ViewProjection);
        var indices = draw.Mesh.Indices;
        _flatShaded = draw.Mesh.NormalMode != 0;
        for (var i = 0; i + TriangleIndices <= indices.Length; i += TriangleIndices)
        {
            DrawTriangle(vertices[indices[i]], vertices[indices[i + SecondIndex]], vertices[indices[i + ThirdIndex]], draw);
        }
    }

    /// <summary>Quantizes a channel to eight bits with round-half-up.</summary>
    /// <param name="value">The channel in zero through one.</param>
    /// <returns>The byte.</returns>
    private static byte Quantize(float value) => (byte)MathF.Floor((Math.Clamp(value, 0, 1) * ByteMaximum) + RoundingOffset);

    /// <summary>Determines whether a material contributes light without an opaque diffuse layer.</summary>
    /// <param name="layers">The material layers.</param>
    /// <returns>True when no layer supplies opaque diffuse coverage.</returns>
    private static bool IsAdditive(ReadOnlySpan<MaterialValues> layers)
    {
        foreach (var layer in layers)
        {
            if (layer.Mask == 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the image a material samples.</summary>
    /// <param name="layers">The material layers.</param>
    /// <returns>The image of the last sampling layer, or null when no layer samples one.</returns>
    private static TextureImage? TextureOf(ReadOnlySpan<MaterialValues> layers)
    {
        TextureImage? texture = null;
        foreach (var layer in layers)
        {
            texture = layer.Texture ?? texture;
        }

        return texture;
    }

    /// <summary>Adds an illuminated channel to a premultiplied destination channel.</summary>
    /// <param name="destination">The existing eight-bit channel.</param>
    /// <param name="value">The additive channel.</param>
    /// <returns>The saturated channel.</returns>
    private static byte Add(byte destination, float value) => (byte)Math.Min(byte.MaxValue, destination + Quantize(value));

    /// <summary>Clips a triangle and fills the pieces.</summary>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    /// <param name="draw">The instance and its resources.</param>
    private void DrawTriangle(in ClipVertex a, in ClipVertex b, in ClipVertex c, in DrawItem draw)
    {
        var faceNormal = FragmentShader.Unit(Vector3.Cross(b.Position - a.Position, c.Position - a.Position));
        var first = LightVertex(a, faceNormal, draw);
        var second = LightVertex(b, faceNormal, draw);
        var third = LightVertex(c, faceNormal, draw);
        Span<ClipVertex> polygon = stackalloc ClipVertex[TriangleClipper.MaximumVertices];
        Span<ClipVertex> scratch = stackalloc ClipVertex[TriangleClipper.MaximumVertices];
        var count = TriangleClipper.Clip(first, second, third, polygon, scratch);
        if (count == 0)
        {
            return;
        }

        var mirrored = draw.Instance.Mirrored != _viewport.CameraMirrored;
        var policy = draw.Instance.Record.FrontFacePolicy != 0;
        for (var k = 1; k + 1 < count; k++)
        {
            var triangle = new ScreenTriangle(polygon[0], polygon[k], polygon[k + 1], _width, _height);
            FillTriangle(triangle, triangle.IsFrontWinding != (policy && mirrored), draw);
        }
    }

    /// <summary>Calculates both face colours before clipping, as WPF's vertex lighting does.</summary>
    /// <param name="vertex">The original transformed vertex.</param>
    /// <param name="faceNormal">The face normal used for flat meshes.</param>
    /// <param name="draw">The instance and its resources.</param>
    /// <returns>The vertex with lit front and back colours.</returns>
    private ClipVertex LightVertex(in ClipVertex vertex, Vector3 faceNormal, in DrawItem draw)
    {
        var normal = _flatShaded ? faceNormal : FragmentShader.Unit(vertex.Normal);
        var front = FragmentShader.Shade(draw.Front, _viewport.Lights, _viewport.Eye, vertex.Position, normal);
        var back = FragmentShader.Shade(draw.Back, _viewport.Lights, _viewport.Eye, vertex.Position, -normal);
        return vertex with { FrontColor = front.Plain, BackColor = back.Plain, FrontTextured = front.Textured, BackTextured = back.Textured };
    }

    /// <summary>Rasterizes one clipped triangle.</summary>
    /// <param name="triangle">The projected triangle.</param>
    /// <param name="front">Whether the face is treated as a front face.</param>
    /// <param name="draw">The instance and its resources.</param>
    private void FillTriangle(in ScreenTriangle triangle, bool front, in DrawItem draw)
    {
        _front = front;
        _material = front ? draw.Front : draw.Back;
        if (!triangle.IsDrawable || _material.Length == 0)
        {
            return;
        }

        _additive = IsAdditive(_material);
        _texture = TextureOf(_material);
        var (minX, maxX, minY, maxY) = triangle.Bounds(_width, _height);
        for (var y = minY; y <= maxY; y++)
        {
            for (var x = minX; x <= maxX; x++)
            {
                if (triangle.TryCover(x, y, out var weights))
                {
                    ShadePixel(triangle, (x, y), weights);
                }
            }
        }
    }

    /// <summary>Depth-tests, shades and writes one covered pixel.</summary>
    /// <param name="triangle">The projected triangle.</param>
    /// <param name="pixel">The pixel coordinates.</param>
    /// <param name="weights">The barycentric weights of the pixel centre.</param>
    private void ShadePixel(in ScreenTriangle triangle, (int X, int Y) pixel, (double W0, double W1, double W2) weights)
    {
        var depth = (float)((weights.W0 * triangle.Z0) + (weights.W1 * triangle.Z1) + (weights.W2 * triangle.Z2));
        var index = (pixel.Y * _width) + pixel.X;
        if (depth is not (>= 0 and <= 1) || depth >= _depth[index])
        {
            return;
        }

        var q0 = weights.W0 * triangle.InverseW0;
        var q1 = weights.W1 * triangle.InverseW1;
        var q2 = weights.W2 * triangle.InverseW2;
        var scale = 1 / (q0 + q1 + q2);
        var a = (float)(q0 * scale);
        var b = (float)(q1 * scale);
        var c = (float)(q2 * scale);
        var color = _front
            ? (triangle.A.FrontColor * a) + (triangle.B.FrontColor * b) + (triangle.C.FrontColor * c)
            : (triangle.A.BackColor * a) + (triangle.B.BackColor * b) + (triangle.C.BackColor * c);
        var coverage = 1F;
        if (_texture is { } texture)
        {
            var response = _front
                ? (triangle.A.FrontTextured * a) + (triangle.B.FrontTextured * b) + (triangle.C.FrontTextured * c)
                : (triangle.A.BackTextured * a) + (triangle.B.BackTextured * b) + (triangle.C.BackTextured * c);
            var texel = texture.Sample((triangle.A.Texture * a) + (triangle.B.Texture * b) + (triangle.C.Texture * c));
            coverage = texel.W;
            if (coverage <= 0)
            {
                return;
            }

            color = (color * coverage) + (response * new Vector3(texel.X, texel.Y, texel.Z));
        }

        WritePixel(index, depth, color, coverage);
    }

    /// <summary>Writes a shaded pixel, replacing, adding to or blending over the existing one.</summary>
    /// <param name="index">The pixel index.</param>
    /// <param name="depth">The depth of the pixel.</param>
    /// <param name="color">The premultiplied colour.</param>
    /// <param name="coverage">The coverage from zero through one.</param>
    private void WritePixel(int index, float depth, Vector3 color, float coverage)
    {
        var offset = index * BytesPerPixel;
        if (_additive)
        {
            _pixels[offset] = Add(_pixels[offset], color.Z);
            _pixels[offset + GreenOffset] = Add(_pixels[offset + GreenOffset], color.Y);
            _pixels[offset + RedOffset] = Add(_pixels[offset + RedOffset], color.X);
            return;
        }

        if (coverage < OpaqueCoverage)
        {
            var through = 1 - coverage;
            _pixels[offset] = Quantize(color.Z + (_pixels[offset] / ByteMaximum * through));
            _pixels[offset + GreenOffset] = Quantize(color.Y + (_pixels[offset + GreenOffset] / ByteMaximum * through));
            _pixels[offset + RedOffset] = Quantize(color.X + (_pixels[offset + RedOffset] / ByteMaximum * through));
            _pixels[offset + AlphaOffset] = Quantize(coverage + (_pixels[offset + AlphaOffset] / ByteMaximum * through));
            return;
        }

        _depth[index] = depth;
        _pixels[offset] = Quantize(color.Z);
        _pixels[offset + GreenOffset] = Quantize(color.Y);
        _pixels[offset + RedOffset] = Quantize(color.X);
        _pixels[offset + AlphaOffset] = Opaque;
    }
}
