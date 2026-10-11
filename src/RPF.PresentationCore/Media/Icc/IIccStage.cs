// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>One step of a managed ICC colour pipeline that converts a run of normalized pixels.</summary>
internal interface IIccStage
{
    /// <summary>Gets the number of channels read for every pixel.</summary>
    int InputChannels { get; }

    /// <summary>Gets the number of channels written for every pixel.</summary>
    int OutputChannels { get; }

    /// <summary>Converts a run of pixels.</summary>
    /// <param name="input">The interleaved input channels.</param>
    /// <param name="output">The interleaved output channels.</param>
    /// <param name="count">The number of pixels.</param>
    void Apply(ReadOnlySpan<float> input, Span<float> output, int count);
}
