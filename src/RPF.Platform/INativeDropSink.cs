// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Receives the drags of the operating system over a window.</summary>
internal interface INativeDropSink
{
    /// <summary>Starts a drag over the window.</summary>
    /// <param name="data">The dragged data, which is read when the target asks for it.</param>
    /// <param name="point">The pointer position in device pixels of the window.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect the window applies.</returns>
    DragDropEffects DragEnter(INativeDropData data, Point point, DragDropEffects allowedEffects);

    /// <summary>Moves the drag over the window.</summary>
    /// <param name="point">The pointer position in device pixels of the window.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect the window applies.</returns>
    DragDropEffects DragOver(Point point, DragDropEffects allowedEffects);

    /// <summary>Ends the drag over the window without a drop.</summary>
    void DragLeave();

    /// <summary>Drops the data on the window.</summary>
    /// <param name="point">The pointer position in device pixels of the window.</param>
    /// <param name="effects">The effect of the last drag-over.</param>
    /// <returns>The effect the window applied.</returns>
    DragDropEffects Drop(Point point, DragDropEffects effects);
}
