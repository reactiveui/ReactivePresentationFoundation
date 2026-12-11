// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks WPF's single-dot custom-place failure through a real GTK chooser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifySingleDotCustomPlace()
    {
        var dialog = new OpenFolderDialog { AddToRecent = false };
        dialog.CustomPlaces.Add(new("."));
        var callbacks = 0;
        dialog.FolderOk += (_, _) => callbacks++;

        var error = await Assert.That(() => dialog.ShowDialog()).Throws<ArgumentException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(callbacks).IsEqualTo(0);

        var driveDialog = new OpenFolderDialog { AddToRecent = false };
        driveDialog.CustomPlaces.Add(new("C:first"));
        driveDialog.CustomPlaces.Add(new(Path.GetTempPath()));
        var driveCallbacks = 0;
        driveDialog.FolderOk += (_, _) => driveCallbacks++;
        var driveError = await Assert.That(() => driveDialog.ShowDialog()).Throws<ArgumentException>();
        await Assert.That(driveError!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(driveError.ParamName).IsNull();
        await Assert.That(driveCallbacks).IsEqualTo(0);

        var invalidPrefixDialog = new OpenFolderDialog { AddToRecent = false };
        invalidPrefixDialog.CustomPlaces.Add(new("1:first"));
        invalidPrefixDialog.CustomPlaces.Add(new(Path.GetTempPath()));
        var invalidPrefixError = await Assert.That(() => invalidPrefixDialog.ShowDialog()).Throws<ArgumentException>();
        await Assert.That(invalidPrefixError!.HResult).IsEqualTo(unchecked((int)0x80070057));

        var longPrefixDialog = new OpenFolderDialog { AddToRecent = false };
        longPrefixDialog.CustomPlaces.Add(new("a_:first"));
        longPrefixDialog.CustomPlaces.Add(new(Path.GetTempPath()));
        var longPrefixError = await Assert.That(() => longPrefixDialog.ShowDialog()).Throws<ArgumentException>();
        await Assert.That(longPrefixError!.HResult).IsEqualTo(unchecked((int)0x80070057));

        var slashColonDialog = new OpenFolderDialog { AddToRecent = false };
        slashColonDialog.CustomPlaces.Add(new("missing-rpf/a:first"));
        slashColonDialog.CustomPlaces.Add(new(Path.GetTempPath()));
        var slashColonError = await Assert.That(() => slashColonDialog.ShowDialog()).Throws<ArgumentException>();
        await Assert.That(slashColonError!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await VerifyInvalidRootedDriveCustomPlaces();
        await VerifyExistingRootedParentCustomPlace();
    }

    /// <summary>Checks rooted drive syntax through the real chooser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyInvalidRootedDriveCustomPlaces()
    {
        const int overlongComponentLength = 256;
        foreach (var path in new[] { "C:/Windows", "C:\\a:first", $"C:\\{new string('a', overlongComponentLength)}" })
        {
            var dialog = new OpenFolderDialog { AddToRecent = false };
            dialog.CustomPlaces.Add(new(path));
            dialog.CustomPlaces.Add(new(Path.GetTempPath()));
            var error = await Assert.That(() => dialog.ShowDialog()).Throws<ArgumentException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        }
    }

    /// <summary>Checks a later invalid component beneath a real Unix literal parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyExistingRootedParentCustomPlace()
    {
        var previousDirectory = Environment.CurrentDirectory;
        var root = Directory.CreateTempSubdirectory("rpf-native-rooted-parent-");
        try
        {
            const string parent = "C:\\rpf-parent";
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, parent));
            Environment.CurrentDirectory = root.FullName;
            var dialog = new OpenFolderDialog { AddToRecent = false };
            dialog.CustomPlaces.Add(new($"{parent}\\child:first"));
            dialog.CustomPlaces.Add(new(root.FullName));
            var error = await Assert.That(() => dialog.ShowDialog()).Throws<ArgumentException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        }
        finally
        {
            Environment.CurrentDirectory = previousDirectory;
            root.Delete(recursive: true);
        }
    }
}
