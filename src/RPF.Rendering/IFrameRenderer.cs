// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Rendering;

/// <summary>Renders portable rectangle frames without a desktop window.</summary>
public interface IFrameRenderer
{
    /// <summary>Gets the backend's diagnostic name.</summary>
    string BackendName { get; }

    /// <summary>Renders a frame into PNG data. Later rectangles paint over earlier ones.</summary>
    /// <param name = "width">The width value.</param>
    /// <param name = "height">The height value.</param>
    /// <param name = "background">The background value.</param>
    /// <param name = "rectangles">The rectangles value.</param>
    /// <returns>The operation result.</returns>
    byte[] RenderPng(int width, int height, FrameColor background, ReadOnlySpan<FrameRectangle> rectangles);
}
