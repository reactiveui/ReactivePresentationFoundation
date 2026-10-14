// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides a real native viewport renderer whose context remains on the owning UI thread.</summary>
public interface IViewportFrameProvider
{
    /// <summary>Prepares changed scene data and acquires a retained BGRA premultiplied frame with bounded native waits.</summary>
    /// <param name="source">The actor-owned source that prepares the immutable scene.</param>
    /// <param name="dpiScaleX">The positive horizontal device scale.</param>
    /// <param name="dpiScaleY">The positive vertical device scale.</param>
    /// <returns>A retained frame, or null when no frame is available.</returns>
    IViewportFrameLease? AcquireFrame(ViewportSceneSource source, double dpiScaleX, double dpiScaleY);
}
