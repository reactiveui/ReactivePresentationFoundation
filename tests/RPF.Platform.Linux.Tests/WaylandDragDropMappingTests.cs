// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Linux.Tests;

/// <summary>Checks the conversion between drag effects and the drag actions of the Wayland protocol.</summary>
public sealed class WaylandDragDropMappingTests
{
    /// <summary>The copy action of the protocol.</summary>
    private const uint CopyAction = 1;

    /// <summary>The move action of the protocol.</summary>
    private const uint MoveAction = 2;

    /// <summary>The ask action of the protocol, which has no effect.</summary>
    private const uint AskAction = 4;

    /// <summary>Copy and move map to the same actions and back; link and scroll have no action.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MapsEffectsAndActions()
    {
        await Assert.That(WaylandNativeWindowBackend.ToActions(DragDropEffects.Copy)).IsEqualTo(CopyAction);
        await Assert.That(WaylandNativeWindowBackend.ToActions(DragDropEffects.Copy | DragDropEffects.Move)).IsEqualTo(CopyAction | MoveAction);
        await Assert.That(WaylandNativeWindowBackend.ToActions(DragDropEffects.Link | DragDropEffects.Scroll)).IsEqualTo(0U);
        await Assert.That(WaylandNativeWindowBackend.ToEffects(MoveAction)).IsEqualTo(DragDropEffects.Move);
        await Assert.That(WaylandNativeWindowBackend.ToEffects(CopyAction | MoveAction | AskAction)).IsEqualTo(DragDropEffects.Copy | DragDropEffects.Move);
        await Assert.That(WaylandNativeWindowBackend.ToEffects(0)).IsEqualTo(DragDropEffects.None);
    }
}
