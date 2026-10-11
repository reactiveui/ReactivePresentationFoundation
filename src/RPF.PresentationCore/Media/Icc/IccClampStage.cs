// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Clips every channel to the range 0 to 1, replacing NaN with 0.</summary>
internal sealed class IccClampStage : IIccStage
{
    /// <summary>The number of channels.</summary>
    private readonly int _channels;

    /// <summary>Initializes a new instance of the <see cref="IccClampStage"/> class.</summary>
    /// <param name="channels">The number of channels.</param>
    internal IccClampStage(int channels) => _channels = channels;

    /// <inheritdoc/>
    public int InputChannels => _channels;

    /// <inheritdoc/>
    public int OutputChannels => _channels;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        int total = count * _channels;
        for (int i = 0; i < total; i++)
        {
            float value = input[i];
            if (value >= 1)
            {
                output[i] = 1;
                continue;
            }

            output[i] = value > 0 ? value : 0;
        }
    }
}
