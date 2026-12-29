// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>An edited file path is rejected while an edited folder path is accepted.</summary>
    /// <param name="validateNames">The dialog's validation option.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFolderEditedExistingFileIsRejected(bool validateNames)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_EDITED_EXISTING_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with the native and edited-existing test flags enabled.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) || !GlibUsesRecentDirectory(data!) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) || string.Equals(data, state, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty rpf-dialog-test-* temporary directories.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-edited-existing-");
        try
        {
            var file = Path.Combine(root.FullName, "existing-file.txt");
            await File.WriteAllTextAsync(file, "folder chooser fixture");
            var directory = Directory.CreateDirectory(Path.Combine(root.FullName, "existing-folder")).FullName;

            var patternFile = Path.Combine(root.FullName, "file*");
            await File.WriteAllTextAsync(patternFile, string.Empty);
            var absent = Path.Combine(root.FullName, "missing-folder");
            foreach (var input in new[] { file, absent, Path.Combine(root.FullName, "invalid<name>"), patternFile, "missing?", Path.Combine(absent, "child*") })
            {
                var rejected = ExerciseFolderEnvironment(root.FullName, input, validateNames, multiselect: false);
                await Assert.That(rejected.Submitted).IsTrue();
                await Assert.That(rejected.ValidationMessage).IsTrue();
                await Assert.That(rejected.Result).IsFalse();
                await Assert.That(rejected.Events).IsEqualTo(0);
            }

            await CheckAcceptedFolderEntries(root.FullName, directory, validateNames);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Existing files are rejected while existing folders are accepted for both validation settings.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NativeFolderInitialExistingFileIsRejected()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) || !GlibUsesRecentDirectory(data!) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) || string.Equals(data, state, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty rpf-dialog-test-* temporary directories.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-existing-file-");
        try
        {
            var file = Path.Combine(root.FullName, "existing-file.txt");
            await File.WriteAllTextAsync(file, "folder chooser fixture");
            var directory = Directory.CreateDirectory(Path.Combine(root.FullName, "existing-folder")).FullName;
            foreach (var validateNames in new[] { true, false })
            {
                var rejected = ExerciseFolderEnvironment(root.FullName, file, validateNames, multiselect: false, initialHint: true);
                await Assert.That(rejected.Submitted).IsTrue();
                await Assert.That(rejected.ValidationMessage).IsTrue();
                await Assert.That(rejected.Result).IsFalse();
                await Assert.That(rejected.Events).IsEqualTo(0);
                await Assert.That(rejected.Names).IsEquivalentTo(new[] { file });

                var accepted = ExerciseFolderEnvironment(root.FullName, directory, validateNames, multiselect: false, initialHint: true);
                await Assert.That(accepted.Submitted).IsTrue();
                await Assert.That(accepted.ValidationMessage).IsFalse();
                await Assert.That(accepted.Result).IsTrue();
                await Assert.That(accepted.Events).IsEqualTo(1);
                await Assert.That(accepted.EventNames).IsEquivalentTo(new[] { directory });
                await Assert.That(accepted.Names).IsEquivalentTo(new[] { directory });
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the selected path at the event and after the chooser closes.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="directory">The existing child.</param>
    /// <param name="validateNames">Whether name validation is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckAcceptedFolderEntries(string root, string directory, bool validateNames)
    {
        var literal = Directory.CreateDirectory(Path.Combine(directory, "literal*")).FullName;
        foreach (var (input, expected) in new[]
        {
            (directory, directory),
            (Path.GetFileName(directory), directory),
            ($"\"{directory}\"", directory),
            (directory + Path.DirectorySeparatorChar, directory),
            (Path.Combine(directory, "missing*"), directory),
            (Path.Combine(root, "missing?"), root),
            (literal, literal),
        })
        {
            var accepted = ExerciseFolderEnvironment(root, input, validateNames, multiselect: false);
            await Assert.That(accepted.Submitted).IsTrue();
            await Assert.That(accepted.ValidationMessage).IsFalse();
            await Assert.That(accepted.Result).IsTrue();
            await Assert.That(accepted.Events).IsEqualTo(1);
            await Assert.That(accepted.EventNames).Count().IsEqualTo(1);
            await Assert.That(accepted.EventNames[0]).IsEqualTo(expected);
            await Assert.That(accepted.Names).IsEquivalentTo(new[] { expected });
        }
    }
}
