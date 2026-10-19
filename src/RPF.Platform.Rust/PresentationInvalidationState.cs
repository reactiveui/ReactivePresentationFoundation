// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Coalesces visual invalidations and framebuffer-size changes into presentation requests.</summary>
internal sealed class PresentationInvalidationState
{
    /// <summary>The width of the last successfully presented framebuffer.</summary>
    private uint _presentedWidth;

    /// <summary>The height of the last successfully presented framebuffer.</summary>
    private uint _presentedHeight;

    /// <summary>Tracks whether a successful presentation establishes reusable dimensions.</summary>
    private bool _hasPresented;

    /// <summary>Tracks whether the visual tree requested another frame.</summary>
    private bool _invalidated = true;

    /// <summary>Requests a presentation while preserving requests raised during an active frame.</summary>
    internal void Invalidate() => _invalidated = true;

    /// <summary>Consumes the current request when a new frame is required.</summary>
    /// <param name="width">The current framebuffer width.</param>
    /// <param name="height">The current framebuffer height.</param>
    /// <returns>Whether the host should render and present.</returns>
    internal bool TryBegin(uint width, uint height)
    {
        if (!_invalidated && _hasPresented && width == _presentedWidth && height == _presentedHeight)
        {
            return false;
        }

        _invalidated = false;
        return true;
    }

    /// <summary>Records the dimensions of a successfully presented frame.</summary>
    /// <param name="width">The presented framebuffer width.</param>
    /// <param name="height">The presented framebuffer height.</param>
    internal void Complete(uint width, uint height)
    {
        _presentedWidth = width;
        _presentedHeight = height;
        _hasPresented = true;
    }
}
