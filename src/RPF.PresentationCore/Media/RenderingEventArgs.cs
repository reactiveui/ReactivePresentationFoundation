// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides the estimated rendering time for a frame.</summary>
public class RenderingEventArgs : EventArgs
{
    /// <summary>Stores the estimated rendering time.</summary>
    private readonly TimeSpan _renderingTime;

    /// <summary>Initializes a new instance of the <see cref="RenderingEventArgs"/> class.</summary>
    /// <param name="renderingTime">The estimated rendering time.</param>
    internal RenderingEventArgs(TimeSpan renderingTime)
    {
        _renderingTime = renderingTime;
    }

    /// <summary>Gets the estimated time at which the next frame will render.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit storage preserves canonical getter metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves canonical getter metadata.")]
    public TimeSpan RenderingTime => _renderingTime;
}
