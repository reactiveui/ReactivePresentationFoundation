// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace System.Windows.Media;

/// <summary>A managed colour transform from one ICC profile to another through the D50 XYZ connection space.</summary>
internal sealed class IccTransform
{
    /// <summary>The number of pixels converted per stage call.</summary>
    private const int ChunkPixels = 256;

    /// <summary>The largest number of channels of any stage.</summary>
    private const int MaximumChannels = 4;

    /// <summary>The largest byte value as a float.</summary>
    private const float ByteMaximum = 255F;

    /// <summary>The number of scratch buffers the stages alternate between.</summary>
    private const int Alternate = 2;

    /// <summary>The rounding offset.</summary>
    private const float Half = 0.5F;

    /// <summary>The stages of the source profile followed by those of the destination profile.</summary>
    private readonly IIccStage[] _stages;

    /// <summary>Initializes a new instance of the <see cref="IccTransform"/> class.</summary>
    /// <param name="stages">The stages in order.</param>
    /// <param name="inputChannels">The device channels of the source.</param>
    /// <param name="outputChannels">The device channels of the destination.</param>
    private IccTransform(IIccStage[] stages, int inputChannels, int outputChannels)
    {
        _stages = stages;
        InputChannels = inputChannels;
        OutputChannels = outputChannels;
    }

    /// <summary>Gets the number of channels of each input pixel.</summary>
    internal int InputChannels { get; }

    /// <summary>Gets the number of channels of each output pixel.</summary>
    internal int OutputChannels { get; }

    /// <summary>Creates the transform between two profiles.</summary>
    /// <param name="source">The source profile.</param>
    /// <param name="destination">The destination profile.</param>
    /// <returns>The transform.</returns>
    /// <exception cref="NotSupportedException">The destination has no transform from the connection space.</exception>
    internal static IccTransform Create(IccProfileStages source, IccProfileStages destination)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        IIccStage[] from = destination.FromPcs ?? throw new NotSupportedException(destination.FromPcsUnavailableReason);
        var stages = new IIccStage[source.ToPcs.Length + from.Length];
        source.ToPcs.CopyTo(stages, 0);
        from.CopyTo(stages, source.ToPcs.Length);
        return new(stages, source.Channels, destination.Channels);
    }

    /// <summary>Converts interleaved normalized pixels. Inputs are clipped to the range 0 to 1 by the first stage.</summary>
    /// <param name="input">The source channels.</param>
    /// <param name="output">The destination channels.</param>
    /// <param name="pixels">The number of pixels.</param>
    internal void Convert(ReadOnlySpan<float> input, Span<float> output, int pixels)
    {
        float[] first = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        float[] second = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        try
        {
            for (int start = 0; start < pixels; start += ChunkPixels)
            {
                int count = Math.Min(ChunkPixels, pixels - start);
                RunChunk(input.Slice(start * InputChannels, count * InputChannels), output.Slice(start * OutputChannels, count * OutputChannels), count, first, second);
            }
        }
        finally
        {
            ArrayPool<float>.Shared.Return(first);
            ArrayPool<float>.Shared.Return(second);
        }
    }

    /// <summary>Converts interleaved eight-bit pixels, rounding to the nearest value.</summary>
    /// <param name="input">The source channels.</param>
    /// <param name="output">The destination channels.</param>
    /// <param name="pixels">The number of pixels.</param>
    internal void Convert(ReadOnlySpan<byte> input, Span<byte> output, int pixels)
    {
        float[] source = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        float[] destination = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        float[] first = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        float[] second = ArrayPool<float>.Shared.Rent(ChunkPixels * MaximumChannels);
        try
        {
            for (int start = 0; start < pixels; start += ChunkPixels)
            {
                int count = Math.Min(ChunkPixels, pixels - start);
                ReadOnlySpan<byte> inBytes = input.Slice(start * InputChannels, count * InputChannels);
                for (int i = 0; i < inBytes.Length; i++)
                {
                    source[i] = inBytes[i] / ByteMaximum;
                }

                RunChunk(source.AsSpan(0, inBytes.Length), destination.AsSpan(0, count * OutputChannels), count, first, second);
                Span<byte> outBytes = output.Slice(start * OutputChannels, count * OutputChannels);
                for (int i = 0; i < outBytes.Length; i++)
                {
                    outBytes[i] = (byte)((destination[i] * ByteMaximum) + Half);
                }
            }
        }
        finally
        {
            ArrayPool<float>.Shared.Return(source);
            ArrayPool<float>.Shared.Return(destination);
            ArrayPool<float>.Shared.Return(first);
            ArrayPool<float>.Shared.Return(second);
        }
    }

    /// <summary>Runs every stage over one chunk.</summary>
    /// <param name="input">The chunk input.</param>
    /// <param name="output">The chunk output.</param>
    /// <param name="count">The number of pixels.</param>
    /// <param name="first">The first scratch buffer.</param>
    /// <param name="second">The second scratch buffer.</param>
    private void RunChunk(ReadOnlySpan<float> input, Span<float> output, int count, float[] first, float[] second)
    {
        ReadOnlySpan<float> current = input;
        for (int i = 0; i < _stages.Length; i++)
        {
            bool last = i == _stages.Length - 1;
            float[] scratch = i % Alternate == 0 ? first : second;
            Span<float> target = last ? output : scratch;
            _stages[i].Apply(current, target, count);
            current = target;
        }
    }
}
