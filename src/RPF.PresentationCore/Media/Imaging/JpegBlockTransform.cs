// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Applies the forward discrete cosine transform and quantization to 8x8 blocks.</summary>
internal static class JpegBlockTransform
{
    /// <summary>The block edge length.</summary>
    private const int Size = JpegPlanes.BlockSize;

    /// <summary>The number of samples in a block.</summary>
    private const int Area = Size * Size;

    /// <summary>The DC normalization numerator.</summary>
    private const float DcNumerator = 1F;

    /// <summary>The AC normalization numerator.</summary>
    private const float AcNumerator = 2F;

    /// <summary>Twice the block size, the cosine argument denominator.</summary>
    private const int DoubleSize = Size * 2;

    /// <summary>The factor doubling a sample index.</summary>
    private const int Two = 2;

    /// <summary>The transform basis, indexed by frequency then sample.</summary>
    private static readonly float[] Basis = CreateBasis();

    /// <summary>Transforms and quantizes a block into zigzag order.</summary>
    /// <param name="plane">The padded level-shifted plane.</param>
    /// <param name="stride">The plane row length.</param>
    /// <param name="left">The block's left sample.</param>
    /// <param name="top">The block's top sample.</param>
    /// <param name="quantization">The natural-order quantization table.</param>
    /// <param name="output">Receives sixty-four quantized coefficients in zigzag order.</param>
    internal static void Forward(float[] plane, int stride, int left, int top, int[] quantization, int[] output)
    {
        Span<float> rows = stackalloc float[Area];
        Span<float> coefficients = stackalloc float[Area];
        for (var y = 0; y < Size; y++)
        {
            var row = plane.AsSpan(((top + y) * stride) + left, Size);
            for (var u = 0; u < Size; u++)
            {
                rows[(y * Size) + u] = Dot(Basis.AsSpan(u * Size, Size), row);
            }
        }

        for (var u = 0; u < Size; u++)
        {
            for (var v = 0; v < Size; v++)
            {
                coefficients[(v * Size) + u] = ColumnDot(Basis.AsSpan(v * Size, Size), rows, u);
            }
        }

        for (var i = 0; i < Area; i++)
        {
            var natural = JpegTables.ZigZag[i];
            output[i] = (int)MathF.Round(coefficients[natural] / quantization[natural]);
        }
    }

    /// <summary>Builds the orthonormal DCT basis.</summary>
    /// <returns>The basis matrix.</returns>
    private static float[] CreateBasis()
    {
        var basis = new float[Area];
        for (var u = 0; u < Size; u++)
        {
            var scale = u == 0 ? MathF.Sqrt(DcNumerator / Size) : MathF.Sqrt(AcNumerator / Size);
            for (var x = 0; x < Size; x++)
            {
                basis[(u * Size) + x] = scale * MathF.Cos((((Two * x) + 1) * u * MathF.PI) / DoubleSize);
            }
        }

        return basis;
    }

    /// <summary>Computes a dot product of two rows.</summary>
    /// <param name="a">The first operand.</param>
    /// <param name="b">The second operand.</param>
    /// <returns>The sum of products.</returns>
    private static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        var sum = 0F;
        for (var i = 0; i < Size; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }

    /// <summary>Computes a dot product against one column of a row-major block.</summary>
    /// <param name="a">The basis row.</param>
    /// <param name="block">The row-major block.</param>
    /// <param name="column">The column index.</param>
    /// <returns>The sum of products.</returns>
    private static float ColumnDot(ReadOnlySpan<float> a, ReadOnlySpan<float> block, int column)
    {
        var sum = 0F;
        for (var i = 0; i < Size; i++)
        {
            sum += a[i] * block[(i * Size) + column];
        }

        return sum;
    }
}
