// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the standalone surface of <see cref="StickyNoteControl"/> and the ink canvas peer.</summary>
public sealed class StickyNoteControlTests
{
    /// <summary>Verifies the commands, schema names and dependency property defaults.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StaticMembersAndDefaults()
    {
        await Assert.That(StickyNoteControl.DeleteNoteCommand.Name).IsEqualTo("DeleteNote");
        await Assert.That(StickyNoteControl.InkCommand.Name).IsEqualTo("Ink");
        await Assert.That(StickyNoteControl.TextSchemaName.Name).IsEqualTo("TextStickyNote");
        await Assert.That(StickyNoteControl.InkSchemaName.Name).IsEqualTo("InkStickyNote");
        await Assert.That((bool)StickyNoteControl.IsExpandedProperty.DefaultMetadata.DefaultValue!).IsTrue();
        await Assert.That(StickyNoteControl.AuthorProperty.ReadOnly).IsTrue();
        await Assert.That(StickyNoteControl.StickyNoteTypeProperty.ReadOnly).IsTrue();
        await Assert.That(StickyNoteControl.IsMouseOverAnchorProperty.ReadOnly).IsTrue();
    }

    /// <summary>Verifies the ink canvas automation peer identity.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InkCanvasPeerReportsClassName()
    {
        var canvas = new InkCanvas();

        var peer = new InkCanvasAutomationPeer(canvas);

        await Assert.That(peer.GetClassName()).IsEqualTo("InkCanvas");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.Owner).IsEqualTo(canvas);
    }
}
