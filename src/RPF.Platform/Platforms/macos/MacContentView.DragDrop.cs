// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>The <c>NSDraggingDestination</c> part of the content view: the drags of other applications and of the window itself arrive here.</summary>
internal sealed partial class MacContentView
{
    /// <summary>Gets or sets the target that receives the drags, or null while the window takes none.</summary>
    internal MacDropTarget? DropTarget { get; set; }

    /// <inheritdoc />
    public override NSDragOperation DraggingEntered(INSDraggingInfo sender) =>
        DropTarget is { } target ? (NSDragOperation)target.Entered(sender.DraggingPasteboard, (ulong)sender.DraggingSourceOperationMask, ClientPixels(sender)) : NSDragOperation.None;

    /// <inheritdoc />
    public override NSDragOperation DraggingUpdated(INSDraggingInfo sender) =>
        DropTarget is { } target ? (NSDragOperation)target.Updated((ulong)sender.DraggingSourceOperationMask, ClientPixels(sender)) : NSDragOperation.None;

    /// <inheritdoc />
    public override void DraggingExited(INSDraggingInfo? sender) => DropTarget?.Exited();

    /// <inheritdoc />
    public override bool PrepareForDragOperation(INSDraggingInfo sender) => DropTarget?.Prepare() ?? false;

    /// <inheritdoc />
    public override bool PerformDragOperation(INSDraggingInfo sender) => DropTarget?.Perform(ClientPixels(sender)) ?? false;

    /// <summary>Converts the position of a drag to pixels of the client area, whose origin is the top left corner.</summary>
    /// <param name="sender">The drag.</param>
    /// <returns>The position.</returns>
    private Point ClientPixels(INSDraggingInfo sender)
    {
        var location = ConvertPointFromView(sender.DraggingLocation, null);
        var scale = Window?.BackingScaleFactor ?? 1;
        return new(location.X * scale, (Bounds.Height - location.Y) * scale);
    }
}
