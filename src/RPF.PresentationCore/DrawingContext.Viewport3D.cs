// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Retains three-dimensional scene commands within ordinary clipping and drawing order.</summary>
public partial class DrawingContext
{
    /// <summary>Retains an actor-owned scene source in the current drawing order.</summary>
    /// <param name="viewport">The actor-owned viewport whose scene source is retained.</param>
    /// <param name="rectangle">The viewport composition rectangle in current drawing coordinates.</param>
    /// <param name="opacity">The opacity applied to the composed viewport surface.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1007", Justification = "Retained drawing commands take bounds by value; canonical Rect has mutable accessor metadata.")]
    internal void DrawViewport(Viewport3DVisual viewport, Rect rectangle, double opacity)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(viewport);
        _commands.Add(new ViewportDrawCommand(viewport.SceneSource, rectangle, opacity));
    }
}
