// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32;

namespace RPF.DesktopSettings.Tests;

/// <summary>Checks the settings handed to the GTK worker without requiring a display.</summary>
public sealed class GtkDialogOptionsTests
{
    /// <summary>Dispatcher callbacks during startup cannot split the chooser and entry settings.</summary>
    /// <param name="enabled">The original flag values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FolderOptionsRemainStableUntilNextShow(bool enabled)
    {
        const string Title = "Pick a folder";
        var client = Guid.NewGuid();
        var model = new OpenFolderDialog
        {
            ClientGuid = client,
            Title = Title,
            AddToRecent = enabled,
            DereferenceLinks = enabled,
            ShowHiddenItems = enabled,
            Multiselect = enabled,
        };
        var first = Capture(model);
        model.ClientGuid = null;
        model.Title = string.Empty;
        model.AddToRecent = !enabled;
        model.DereferenceLinks = !enabled;
        model.ShowHiddenItems = !enabled;
        model.Multiselect = !enabled;
        var second = Capture(model);

        static GtkDialogOptions Capture(OpenFolderDialog dialog)
        {
            using var session = new GtkDialogSession(dialog);
            return session.Options;
        }

        await Assert.That(first.ClientGuid).IsEqualTo(client);
        await Assert.That(first.Title).IsEqualTo(Title);
        await Assert.That(first.AddToRecent).IsEqualTo(enabled);
        await Assert.That(first.DereferenceLinks).IsEqualTo(enabled);
        await Assert.That(first.ShowHiddenItems).IsEqualTo(enabled);
        await Assert.That(first.Multiselect).IsEqualTo(enabled);
        await Assert.That(first.Saving).IsFalse();
        await Assert.That(second.ClientGuid).IsNull();
        await Assert.That(second.Title).IsEmpty();
        await Assert.That(second.AddToRecent).IsEqualTo(!enabled);
        await Assert.That(second.DereferenceLinks).IsEqualTo(!enabled);
        await Assert.That(second.ShowHiddenItems).IsEqualTo(!enabled);
        await Assert.That(second.Multiselect).IsEqualTo(!enabled);
    }

    /// <summary>Only single-file open dialogs that allow new names use save mode.</summary>
    /// <param name="exists">Whether the file must exist.</param>
    /// <param name="multiple">Whether the chooser allows multiple paths.</param>
    /// <param name="saving">The expected native mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, true)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, true, false)]
    public async Task FileActionMatchesSelectionMode(bool exists, bool multiple, bool saving)
    {
        var model = new OpenFileDialog { CheckFileExists = exists, Multiselect = multiple };
        var open = new GtkDialogOptions(model);
        var save = new GtkDialogOptions(new SaveFileDialog());
        await Assert.That(open.Multiselect).IsEqualTo(multiple);
        await Assert.That(open.Saving).IsEqualTo(saving);
        await Assert.That(save.Saving).IsTrue();
        await Assert.That(save.Multiselect).IsFalse();
    }
}
