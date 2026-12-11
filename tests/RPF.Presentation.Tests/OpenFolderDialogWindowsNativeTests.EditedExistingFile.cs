// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Checks edited paths through the public Windows Shell folder picker.</summary>
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>The edited-file case with validation enabled.</summary>
    private const string EditedFileTrue = "file-true";

    /// <summary>Checks edited existing files and folders under both validation settings.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NativeEditedExistingFileOrFolder()
    {
        var selected = Environment.GetEnvironmentVariable("RPF_WPF_EDIT_CASE");
        var stagePath = Environment.GetEnvironmentVariable("RPF_EDITED_FOLDER_STAGE");
        if (!Enabled() || string.IsNullOrEmpty(stagePath) || !IsEditedCase(selected))
        {
            Skip.Test("Requires an interactive Windows desktop and a supervised edited-name case.");
            return;
        }

        var validate = selected is EditedFileTrue or "folder-true";
        var file = selected is "file-false" or EditedFileTrue;
        var root = Directory.CreateTempSubdirectory("rpf-native-edited-existing-");
        try
        {
            var existingFile = Path.Combine(root.FullName, "existing-file.txt");
            await File.WriteAllTextAsync(existingFile, "folder chooser fixture");
            var folder = Directory.CreateDirectory(Path.Combine(root.FullName, "existing-folder")).FullName;
            var target = file ? existingFile : folder;
            var actual = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, $"edited existing {(file ? "file" : "folder")} validate {validate}");
                dialog.ValidateNames = validate;
                var calls = 0;
                string[] eventNames = [];
                dialog.FolderOk += (_, _) =>
                {
                    calls++;
                    eventNames = dialog.FolderNames;
                };
                File.WriteAllText(stagePath, $"{validate}|{file}|{target}");
                var result = dialog.ShowDialog();
                return (Result: result, Calls: calls, EventNames: eventNames, Names: dialog.FolderNames);
            });

            if (file)
            {
                await Assert.That(actual.Result).IsFalse();
                await Assert.That(actual.Calls).IsEqualTo(0);
            }
            else
            {
                await Assert.That(actual.Result).IsTrue();
                await Assert.That(actual.Calls).IsEqualTo(1);
                await Assert.That(actual.EventNames).IsEquivalentTo(new[] { target });
                await Assert.That(actual.Names).IsEquivalentTo(new[] { target });
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks whether the supervisor selected a supported test case.</summary>
    /// <param name="selected">The requested case.</param>
    /// <returns>Whether the value identifies an edited-file or edited-folder case.</returns>
    private static bool IsEditedCase(string? selected) => selected is "file-false" or EditedFileTrue or "folder-false" or "folder-true";
}
