// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Takes the <c>NSDraggingDestination</c> callbacks of the content view to the drop sink of the window and gives AppKit the operation the window answers with.</summary>
internal sealed class MacDropTarget
{
    /// <summary>The window that receives the drag.</summary>
    private readonly INativeDropSink _sink;

    /// <summary>The operations the source of the drag allows.</summary>
    private ulong _sourceMask;

    /// <summary>The effect the window answered last.</summary>
    private DragDropEffects _effect;

    /// <summary>Initializes a new instance of the <see cref="MacDropTarget"/> class.</summary>
    /// <param name="sink">The window that receives the drags.</param>
    internal MacDropTarget(INativeDropSink sink) => _sink = sink;

    /// <summary>Starts a drag over the window.</summary>
    /// <param name="pasteboard">The drag pasteboard.</param>
    /// <param name="sourceMask">The operations the source allows, as <c>NSDragOperation</c>.</param>
    /// <param name="point">The pointer position in pixels of the client area.</param>
    /// <returns>The operation the window answers with, as <c>NSDragOperation</c>.</returns>
    internal ulong Entered(NSPasteboard pasteboard, ulong sourceMask, Point point)
    {
        _sourceMask = sourceMask;
        ReportKeys();
        _effect = _sink.DragEnter(new MacDropData(pasteboard), point, MacDragOperations.ToEffects(sourceMask));
        return MacDragOperations.ToOperation(_effect, sourceMask);
    }

    /// <summary>Moves the drag over the window.</summary>
    /// <param name="sourceMask">The operations the source allows, which AppKit changes with the modifier keys.</param>
    /// <param name="point">The pointer position in pixels of the client area.</param>
    /// <returns>The operation the window answers with.</returns>
    internal ulong Updated(ulong sourceMask, Point point)
    {
        _sourceMask = sourceMask;
        ReportKeys();
        _effect = _sink.DragOver(point, MacDragOperations.ToEffects(sourceMask));
        return MacDragOperations.ToOperation(_effect, sourceMask);
    }

    /// <summary>Ends the drag over the window without a drop.</summary>
    internal void Exited()
    {
        _sink.DragLeave();
        ForgetKeys();
    }

    /// <summary>Tells whether the window accepts the drop that the user is about to make.</summary>
    /// <returns>Whether the last answer of the window was an effect the source allows.</returns>
    internal bool Prepare() => MacDragOperations.ToOperation(_effect, _sourceMask) != MacDragOperations.None;

    /// <summary>Drops the data on the window.</summary>
    /// <param name="point">The pointer position in pixels of the client area.</param>
    /// <returns>Whether the window took the data.</returns>
    internal bool Perform(Point point)
    {
        ReportKeys();
        var applied = _sink.Drop(point, _effect);
        ForgetKeys();
        return applied != DragDropEffects.None;
    }

    /// <summary>Gives the window the modifier keys and mouse buttons that are held now.</summary>
    private void ReportKeys() =>
        (_sink as INativeDropKeyStates)?.SetNativeKeyStates(MacDragKeyStates.From((ulong)NSEvent.CurrentModifierFlags, (ulong)NSEvent.CurrentPressedMouseButtons));

    /// <summary>Lets the window read the keyboard again.</summary>
    private void ForgetKeys() => (_sink as INativeDropKeyStates)?.SetNativeKeyStates(null);
}
