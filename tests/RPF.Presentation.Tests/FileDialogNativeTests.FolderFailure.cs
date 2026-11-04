// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks failure propagation, selection rollback and chooser recovery.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedFolderFailure()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-failure-");
        try
        {
            var previous = Directory.CreateDirectory(Path.Combine(root.FullName, "previous")).FullName;
            var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected")).FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = previous, AddToRecent = false };
            var expected = new IOException("folder callback failure");
            var count = 0;
            string? observed = null;
            dialog.FolderOk += (_, _) =>
            {
                count++;
                observed = dialog.FolderName;
                throw expected;
            };

            Exception? failure = null;
            try
            {
                _ = Drive(() => dialog.ShowDialog(), (window, _, tick) => SelectFolderWhenLoaded(window, tick, selected));
            }
            catch (IOException exception)
            {
                failure = exception;
            }

            var retry = Drive(
                () => new OpenFolderDialog { InitialDirectory = root.FullName, AddToRecent = false }.ShowDialog(),
                static (window, _, _) => NativeMethods.Respond(window, Cancel));
            await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
            await Assert.That(count).IsEqualTo(1);
            await Assert.That(observed).IsEqualTo(selected);
            await Assert.That(dialog.FolderName).IsEqualTo(previous);
            await Assert.That(dialog.FolderNames).IsEquivalentTo(new[] { previous });
            await Assert.That(retry).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
